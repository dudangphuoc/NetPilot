#!/usr/bin/env bash
# Mail server on a small VPS, outside k3s (C-45): Postfix + Dovecot + Rspamd from Ubuntu /
# rspamd.com packages, Roundcube (webmail) + PostfixAdmin (admin UI) from their GitHub releases, data in SQLite (no DB
# server: the VPS is small). Web listens on 127.0.0.1/10.8.0.1:18080 and is published by Traefik on the k3s host (gitops mailWeb).
# Passwords are generated on the server into /root/mail-credentials (0600) and never printed.
#   deploy/mail/install.sh [--host <ssh-host>]      (idempotent; re-run after changing a version)
#   Env from deploy/ops.env: MAIL_SSH, MAIL_DOMAIN, MAIL_WG_IP
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
HOST="${MAIL_SSH:?set MAIL_SSH in deploy/ops.env}"
[ "${1:-}" = "--host" ] && HOST="$2"
: "${MAIL_DOMAIN:?set MAIL_DOMAIN in deploy/ops.env}" "${MAIL_WG_IP:?set MAIL_WG_IP in deploy/ops.env}"

ssh -o BatchMode=yes "$HOST" ROUNDCUBE=1.6.22 POSTFIXADMIN=4.0.7 DOMAIN="$MAIL_DOMAIN" MAILHOST="mail.$MAIL_DOMAIN" WGIP="$MAIL_WG_IP" \
  nice -n 10 bash -s <<'REMOTE'
set -euo pipefail
trap 'echo "install failed at remote line $LINENO" >&2' ERR
export DEBIAN_FRONTEND=noninteractive
creds=/root/mail-credentials db=/var/lib/postfixadmin/postfixadmin.db
rand() { head -c 48 /dev/urandom | base64 | tr -d '/+=' | head -c "$1"; }

# --- packages -----------------------------------------------------------------------------------------------------------
install -d -m 0755 /etc/apt/keyrings
[ -s /etc/apt/keyrings/rspamd.gpg ] || curl -fsSL https://rspamd.com/apt-stable/gpg.key | gpg --dearmor -o /etc/apt/keyrings/rspamd.gpg
echo "deb [signed-by=/etc/apt/keyrings/rspamd.gpg] https://rspamd.com/apt-stable/ jammy main" > /etc/apt/sources.list.d/rspamd.list
echo "postfix postfix/main_mailer_type select Internet Site" | debconf-set-selections
echo "postfix postfix/mailname string $MAILHOST" | debconf-set-selections
apt-get update -qq
apt-get install -y -qq --no-install-recommends postfix postfix-sqlite dovecot-core dovecot-imapd dovecot-lmtpd \
  dovecot-sqlite dovecot-sieve dovecot-managesieved rspamd redis-server nginx php8.1-fpm php8.1-sqlite3 php8.1-intl \
  php8.1-mbstring php8.1-xml php8.1-curl php8.1-zip php8.1-gd sqlite3 certbot ssl-cert swaks libnet-ssleay-perl libio-socket-ssl-perl >/dev/null

# --- users, credentials -------------------------------------------------------------------------------------------------
id -u vmail >/dev/null 2>&1 || useradd -r -u 5000 -U -d /var/vmail -s /usr/sbin/nologin vmail
install -d -m 0770 -o vmail -g vmail /var/vmail
# PostfixAdmin/Roundcube write as www-data; Postfix's proxymap keeps only its primary group, so the DB group is postfix.
install -d -m 2770 -o www-data -g postfix /var/lib/postfixadmin
if [ ! -s "$creds" ]; then
  umask 077
  cat > "$creds" <<C
# $DOMAIN mail (C-45). Admin UI: https://$MAILHOST/postfixadmin/   Webmail: https://$MAILHOST/
ADMIN_USER=admin@$DOMAIN
ADMIN_PASSWORD=$(rand 20)
NOREPLY_USER=no-reply@$DOMAIN
NOREPLY_PASSWORD=$(rand 28)
POSTFIXADMIN_SETUP_PASSWORD=$(rand 24)
ROUNDCUBE_DES_KEY=$(rand 24)
C
fi
chmod 0600 "$creds"
. "$creds"

# --- TLS: Let's Encrypt (certbot webroot, challenge routed by Traefik) or snakeoil until issued --------------------------
install -d -m 0755 /var/www/letsencrypt
if [ -s /etc/letsencrypt/live/$MAILHOST/fullchain.pem ]; then
  cert=/etc/letsencrypt/live/$MAILHOST/fullchain.pem key=/etc/letsencrypt/live/$MAILHOST/privkey.pem
else
  cert=/etc/ssl/certs/ssl-cert-snakeoil.pem key=/etc/ssl/private/ssl-cert-snakeoil.key
fi
install -d -m 0755 /etc/letsencrypt/renewal-hooks/deploy
printf '#!/bin/sh\nsystemctl reload postfix dovecot\n' > /etc/letsencrypt/renewal-hooks/deploy/mail-reload
chmod 0755 /etc/letsencrypt/renewal-hooks/deploy/mail-reload

# --- PostfixAdmin ------------------------------------------------------------------------------------------------------
pfa=/opt/postfixadmin
if [ "$(cat $pfa/.version 2>/dev/null)" != "$POSTFIXADMIN" ]; then
  tmp=$(mktemp -d)
  curl -fsSL -o "$tmp/p.tgz" "https://github.com/postfixadmin/postfixadmin/releases/download/v$POSTFIXADMIN/postfixadmin-v$POSTFIXADMIN-php74.tar.gz"
  rm -rf "$pfa.new"; mkdir -p "$pfa.new"; tar --no-same-owner -xzf "$tmp/p.tgz" -C "$pfa.new" --strip-components=1; rm -rf "$tmp"
  [ -f "$pfa/config.local.php" ] && cp -p "$pfa/config.local.php" "$pfa.new/"
  rm -rf "$pfa"; mv "$pfa.new" "$pfa"; chmod 0755 "$pfa"; echo "$POSTFIXADMIN" > "$pfa/.version"
fi
install -d -m 0750 -o www-data -g www-data "$pfa/templates_c"
setup_hash=$(php -r 'echo password_hash($argv[1], PASSWORD_DEFAULT);' "$POSTFIXADMIN_SETUP_PASSWORD")
cat > "$pfa/config.local.php" <<PHP
<?php
\$CONF['configured'] = true;
\$CONF['setup_password'] = '$setup_hash';
\$CONF['database_type'] = 'sqlite';
\$CONF['database_name'] = '$db';
\$CONF['admin_email'] = 'postmaster@$DOMAIN';
\$CONF['default_language'] = 'en';
\$CONF['encrypt'] = 'php_crypt:BLOWFISH';
\$CONF['password_validation'] = ['/.{10}/' => 'password_too_short 10'];
\$CONF['domain_path'] = 'YES';
\$CONF['domain_in_mailbox'] = 'NO';
\$CONF['default_aliases'] = ['abuse' => 'admin@$DOMAIN', 'hostmaster' => 'admin@$DOMAIN',
  'postmaster' => 'admin@$DOMAIN', 'webmaster' => 'admin@$DOMAIN'];
\$CONF['quota'] = 'NO';
\$CONF['fetchmail'] = 'NO';
\$CONF['vacation'] = 'NO';
\$CONF['sendmail'] = 'YES';
\$CONF['footer_text'] = 'Webmail';
\$CONF['footer_link'] = 'https://$MAILHOST/';
\$CONF['show_footer_text'] = 'YES';
PHP
chown root:www-data "$pfa/config.local.php"; chmod 0640 "$pfa/config.local.php"
[ -f "$db" ] || touch "$db"
chown www-data:postfix "$db"; chmod 0660 "$db"
sudo -u www-data php "$pfa/public/upgrade.php" >/dev/null
cli() { sudo -u www-data php "$pfa/scripts/postfixadmin-cli.php" "$@"; }
has() { [ -n "$(sqlite3 "$db" "$1")" ]; }
has "SELECT 1 FROM domain WHERE domain='$DOMAIN'" || cli domain add "$DOMAIN" --description "$DOMAIN" --aliases 0 --mailboxes 0 \
  --active 1 --default-aliases 1 >/dev/null
has "SELECT 1 FROM admin WHERE username='$ADMIN_USER'" || cli admin add "$ADMIN_USER" --password "$ADMIN_PASSWORD" \
  --password2 "$ADMIN_PASSWORD" --superadmin 1 --active 1 >/dev/null
for m in ADMIN NOREPLY; do
  u=${m}_USER p=${m}_PASSWORD
  has "SELECT 1 FROM mailbox WHERE username='${!u}'" || cli mailbox add "${!u}" --password "${!p}" --password2 "${!p}" \
    --name "${!u%@*}" --active 1 >/dev/null
done

# --- Postfix -----------------------------------------------------------------------------------------------------------
install -d -m 0750 -o root -g postfix /etc/postfix/sql
q() { printf 'dbpath = %s\nquery = %s\n' "$db" "$2" > "/etc/postfix/sql/$1.cf"; }
q domains "SELECT domain FROM domain WHERE domain='%s' AND active=1"
q aliases "SELECT goto FROM alias WHERE address='%s' AND active=1"
q mailboxes "SELECT maildir FROM mailbox WHERE username='%s' AND active=1"
q sender-login "SELECT username FROM mailbox WHERE username='%s' AND active=1 UNION SELECT goto FROM alias WHERE address='%s' AND active=1"
chown root:postfix /etc/postfix/sql/*.cf; chmod 0640 /etc/postfix/sql/*.cf
postconf -e "myhostname = $MAILHOST" "mydomain = $DOMAIN" 'myorigin = $mydomain' 'mydestination = localhost' \
  'inet_interfaces = all' 'inet_protocols = ipv4' 'mynetworks = 127.0.0.0/8' \
  'virtual_mailbox_domains = proxy:sqlite:/etc/postfix/sql/domains.cf' \
  'virtual_alias_maps = proxy:sqlite:/etc/postfix/sql/aliases.cf' \
  'virtual_mailbox_maps = proxy:sqlite:/etc/postfix/sql/mailboxes.cf' \
  'smtpd_sender_login_maps = proxy:sqlite:/etc/postfix/sql/sender-login.cf' \
  'virtual_transport = lmtp:unix:private/dovecot-lmtp' \
  'smtpd_sasl_type = dovecot' 'smtpd_sasl_path = private/auth' 'smtpd_sasl_auth_enable = no' \
  "smtpd_tls_cert_file = $cert" "smtpd_tls_key_file = $key" 'smtpd_tls_security_level = may' \
  'smtp_tls_security_level = may' 'smtpd_tls_protocols = !SSLv2,!SSLv3,!TLSv1,!TLSv1.1' \
  'smtpd_tls_mandatory_protocols = !SSLv2,!SSLv3,!TLSv1,!TLSv1.1' 'smtpd_tls_loglevel = 1' \
  'smtpd_helo_required = yes' 'disable_vrfy_command = yes' \
  'local_header_rewrite_clients = permit_inet_interfaces,permit_mynetworks,permit_sasl_authenticated' \
  'smtpd_relay_restrictions = permit_mynetworks,permit_sasl_authenticated,reject_unauth_destination' \
  'smtpd_recipient_restrictions = permit_mynetworks,permit_sasl_authenticated,reject_unauth_destination,reject_unknown_recipient_domain' \
  'smtpd_milters = inet:127.0.0.1:11332' 'non_smtpd_milters = $smtpd_milters' 'milter_default_action = accept' \
  'milter_protocol = 6' 'message_size_limit = 26214400' 'mailbox_size_limit = 0' 'biff = no' 'append_dot_mydomain = no'
if ! grep -q '^# copilot-mail submission' /etc/postfix/master.cf; then
  cat >> /etc/postfix/master.cf <<'M'
# copilot-mail submission (C-45): 587 STARTTLS and 465 implicit TLS, SASL via Dovecot, sender must match the login
submission inet n       -       y       -       -       smtpd
  -o syslog_name=postfix/submission
  -o smtpd_tls_security_level=encrypt
  -o smtpd_sasl_auth_enable=yes
  -o smtpd_tls_auth_only=yes
  -o smtpd_client_restrictions=permit_sasl_authenticated,reject
  -o smtpd_sender_restrictions=reject_sender_login_mismatch
  -o smtpd_relay_restrictions=permit_sasl_authenticated,reject
  -o milter_macro_daemon_name=ORIGINATING
submissions inet n      -       y       -       -       smtpd
  -o syslog_name=postfix/submissions
  -o smtpd_tls_wrappermode=yes
  -o smtpd_sasl_auth_enable=yes
  -o smtpd_client_restrictions=permit_sasl_authenticated,reject
  -o smtpd_sender_restrictions=reject_sender_login_mismatch
  -o smtpd_relay_restrictions=permit_sasl_authenticated,reject
  -o milter_macro_daemon_name=ORIGINATING
M
fi
grep -q '^root:' /etc/aliases && sed -i "s/^root:.*/root: admin@$DOMAIN/" /etc/aliases || echo "root: admin@$DOMAIN" >> /etc/aliases
newaliases

# --- Dovecot -----------------------------------------------------------------------------------------------------------
sed -i 's/^!include auth-system.conf.ext/#!include auth-system.conf.ext/; s/^#!include auth-sql.conf.ext/!include auth-sql.conf.ext/' \
  /etc/dovecot/conf.d/10-auth.conf
cat > /etc/dovecot/dovecot-sql.conf.ext <<D
driver = sqlite
connect = $db
default_pass_scheme = BLF-CRYPT
password_query = SELECT username AS user, password FROM mailbox WHERE username = '%u' AND active = 1
user_query = SELECT '/var/vmail/' || maildir AS home, 5000 AS uid, 5000 AS gid FROM mailbox WHERE username = '%u' AND active = 1
iterate_query = SELECT username AS user FROM mailbox WHERE active = 1
D
chmod 0640 /etc/dovecot/dovecot-sql.conf.ext; chown root:dovecot /etc/dovecot/dovecot-sql.conf.ext
install -d -m 0755 /etc/dovecot/sieve
cat > /etc/dovecot/sieve/spam-to-junk.sieve <<'S'
require ["fileinto", "mailbox"];
if header :contains "X-Spam" "Yes" { fileinto :create "Junk"; stop; }
S
sievec /etc/dovecot/sieve/spam-to-junk.sieve
cat > /etc/dovecot/local.conf <<D
# copilot-mail (C-45)
protocols = imap lmtp sieve
mail_location = maildir:~/Maildir
first_valid_uid = 5000
disable_plaintext_auth = yes
auth_mechanisms = plain login
ssl = yes
ssl_cert = <$cert
ssl_key = <$key
ssl_min_protocol = TLSv1.2
postmaster_address = postmaster@$DOMAIN
service imap-login {
  inet_listener imap {
    address = 127.0.0.1
    port = 143
  }
  inet_listener imaps {
    port = 993
    ssl = yes
  }
}
service managesieve-login {
  inet_listener sieve {
    address = 127.0.0.1
    port = 4190
  }
}
service lmtp {
  unix_listener /var/spool/postfix/private/dovecot-lmtp {
    mode = 0600
    user = postfix
    group = postfix
  }
}
service auth {
  unix_listener /var/spool/postfix/private/auth {
    mode = 0660
    user = postfix
    group = postfix
  }
}
protocol lmtp {
  mail_plugins = \$mail_plugins sieve
}
plugin {
  sieve_before = /etc/dovecot/sieve/spam-to-junk.sieve
}
namespace inbox {
  mailbox Drafts {
    special_use = \Drafts
    auto = subscribe
  }
  mailbox Junk {
    special_use = \Junk
    auto = subscribe
  }
  mailbox Trash {
    special_use = \Trash
    auto = subscribe
  }
  mailbox Sent {
    special_use = \Sent
    auto = subscribe
  }
  mailbox Archive {
    special_use = \Archive
    auto = subscribe
  }
}
D

# --- Rspamd (spam filter + DKIM signing), small footprint --------------------------------------------------------------
install -d -m 0750 -o _rspamd -g _rspamd /var/lib/rspamd/dkim
dkim=/var/lib/rspamd/dkim/$DOMAIN.mail.key
[ -s "$dkim" ] || rspamadm dkim_keygen -s mail -d "$DOMAIN" -b 2048 -k "$dkim" > "/var/lib/rspamd/dkim/$DOMAIN.mail.txt"
chown _rspamd:_rspamd /var/lib/rspamd/dkim/*; chmod 0640 "$dkim"
cat > /etc/rspamd/local.d/dkim_signing.conf <<'R'
path = "/var/lib/rspamd/dkim/$domain.$selector.key";
selector = "mail";
allow_username_mismatch = true;
R
cp /etc/rspamd/local.d/dkim_signing.conf /etc/rspamd/local.d/arc.conf
# 127.0.0.1:6379 is DNATed to a k3s pod's hostPort on rvs, so the mail Redis listens on 6390.
sed -i 's/^port 6379$/port 6390/' /etc/redis/redis.conf
echo 'servers = "127.0.0.1:6390";' > /etc/rspamd/local.d/redis.conf
echo 'count = 1;' > /etc/rspamd/local.d/worker-normal.inc
printf 'milter = yes;\ntimeout = 120s;\nupstream "local" { default = yes; self_scan = yes; }\ncount = 1;\n' \
  > /etc/rspamd/local.d/worker-proxy.inc
echo 'extended_spam_headers = true;' > /etc/rspamd/local.d/milter_headers.conf

# --- Roundcube ---------------------------------------------------------------------------------------------------------
rc=/var/www/roundcube
if [ "$(cat $rc/.version 2>/dev/null)" != "$ROUNDCUBE" ]; then
  tmp=$(mktemp -d)
  curl -fsSL -o "$tmp/r.tgz" "https://github.com/roundcube/roundcubemail/releases/download/$ROUNDCUBE/roundcubemail-$ROUNDCUBE-complete.tar.gz"
  rm -rf "$rc.new"; mkdir -p "$rc.new"; tar --no-same-owner -xzf "$tmp/r.tgz" -C "$rc.new" --strip-components=1; rm -rf "$tmp"
  rm -rf "$rc.new/installer"
  rm -rf "$rc"; mv "$rc.new" "$rc"; chmod 0755 "$rc"; echo "$ROUNDCUBE" > "$rc/.version"
fi
install -d -m 0750 -o www-data -g www-data /var/lib/roundcube /var/lib/roundcube/temp /var/log/roundcube
cat > "$rc/config/config.inc.php" <<PHP
<?php
\$config = [];
\$config['db_dsnw'] = 'sqlite:////var/lib/roundcube/roundcube.db?mode=0640';
\$config['imap_host'] = 'localhost:143';
\$config['smtp_host'] = 'tls://127.0.0.1:587';
\$config['smtp_user'] = '%u';
\$config['smtp_pass'] = '%p';
\$config['smtp_conn_options'] = ['ssl' => ['verify_peer' => false, 'verify_peer_name' => false]];
\$config['username_domain'] = '$DOMAIN';
\$config['mail_domain'] = '$DOMAIN';
\$config['product_name'] = 'Hexbox Mail';
\$config['des_key'] = '$ROUNDCUBE_DES_KEY';
\$config['plugins'] = ['archive', 'zipdownload', 'password', 'managesieve', 'markasjunk'];
\$config['skin'] = 'elastic';
\$config['language'] = 'vi_VN';
\$config['use_https'] = true;
\$config['enable_installer'] = false;
\$config['temp_dir'] = '/var/lib/roundcube/temp/';
\$config['log_dir'] = '/var/log/roundcube/';
\$config['managesieve_host'] = 'localhost:4190';
\$config['password_driver'] = 'sql';
\$config['password_db_dsn'] = 'sqlite:///$db';
\$config['password_query'] = "UPDATE mailbox SET password=%P, modified=datetime('now') WHERE username=%u";
\$config['password_algorithm'] = 'blowfish-crypt';
\$config['password_minimum_length'] = 10;
\$config['password_confirm_current'] = true;
PHP
chown root:www-data "$rc/config/config.inc.php"; chmod 0640 "$rc/config/config.inc.php"
sqlite3 /var/lib/roundcube/roundcube.db "SELECT 1 FROM system" >/dev/null 2>&1 ||
  sudo -u www-data "$rc/bin/initdb.sh" --dir="$rc/SQL" >/dev/null

# --- PHP-FPM + nginx (web on the WireGuard address only; Traefik on the k3s host publishes it) -------------------------------
sed -i 's/^pm = .*/pm = ondemand/; s/^pm.max_children = .*/pm.max_children = 4/' /etc/php/8.1/fpm/pool.d/www.conf
printf 'upload_max_filesize = 25M\npost_max_size = 30M\nexpose_php = Off\n' > /etc/php/8.1/fpm/conf.d/99-mail.ini
rm -f /etc/nginx/sites-enabled/default
cat > /etc/nginx/sites-available/mail <<N
server {
  listen 127.0.0.1:18080;
  listen $WGIP:18080;
  server_name _;
  client_max_body_size 30m;
  server_tokens off;
  root $rc/public_html;
  index index.php;
  location ^~ /.well-known/acme-challenge/ { root /var/www/letsencrypt; default_type text/plain; }
  location = /postfixadmin { return 301 https://\$host/postfixadmin/; }
  location ^~ /postfixadmin/ {
    alias $pfa/public/;
    index index.php;
    location ~ \.php\$ {
      include fastcgi_params;
      fastcgi_param SCRIPT_FILENAME \$request_filename;
      fastcgi_param HTTPS on;
      fastcgi_pass unix:/run/php/php8.1-fpm.sock;
    }
  }
  location / { try_files \$uri \$uri/ /index.php?\$args; }
  location ~ \.php\$ {
    include fastcgi_params;
    fastcgi_param SCRIPT_FILENAME \$document_root\$fastcgi_script_name;
    fastcgi_param HTTPS on;
    fastcgi_pass unix:/run/php/php8.1-fpm.sock;
  }
}
N
ln -sf /etc/nginx/sites-available/mail /etc/nginx/sites-enabled/mail
install -d /etc/systemd/system/nginx.service.d
printf '[Unit]\nAfter=wg-quick@wg0.service\nWants=wg-quick@wg0.service\n' > /etc/systemd/system/nginx.service.d/wg.conf
systemctl daemon-reload
nginx -t -q

for s in redis-server rspamd dovecot postfix php8.1-fpm nginx; do systemctl enable -q "$s"; systemctl restart "$s"; done
sleep 3
for s in redis-server rspamd dovecot postfix php8.1-fpm nginx; do printf '%s=%s ' "$s" "$(systemctl is-active "$s")"; done; echo
echo "DKIM record (mail._domainkey.$DOMAIN):"; cat "/var/lib/rspamd/dkim/$DOMAIN.mail.txt"
REMOTE
