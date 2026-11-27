#!/usr/bin/env bash
# Stalwart mail server on the rvs VPS (45.119.212.162), outside k3s (C-43): runs as a systemd service so mail keeps
# working when cenos (the only k3s control plane) is down. Mirrors the official get.stalw.art install.sh, but pins the
# version, keeps the bootstrap admin password in the env file (root:stalwart 0640) instead of the logs, and caps memory
# so the k3s agent on this small host is never starved.
#   deploy/mail/install.sh [--host 45.119.212.162-vps]      (idempotent; re-run to upgrade by changing VERSION)
set -euo pipefail
VERSION=v1.1.0
HOST=45.119.212.162-vps
[ "${1:-}" = "--host" ] && HOST="$2"

ssh -o BatchMode=yes "$HOST" VERSION="$VERSION" bash -s <<'REMOTE'
set -euo pipefail
arch=x86_64-unknown-linux-gnu
bin=/usr/local/bin/stalwart conf=/etc/stalwart data=/var/lib/stalwart logs=/var/log/stalwart
id -u stalwart >/dev/null 2>&1 || useradd stalwart -s /usr/sbin/nologin -M -r -U
install -d -m 0750 -o stalwart -g stalwart "$conf"   # the setup wizard writes config.json here
install -d -m 0750 -o stalwart -g stalwart "$data" "$logs"

current="$($bin --version 2>/dev/null | awk '{print $NF}' || true)"
if [ "v${current#v}" != "$VERSION" ]; then
  tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
  curl --proto '=https' --tlsv1.2 -fsSL -o "$tmp/s.tgz" "https://github.com/stalwartlabs/stalwart/releases/download/${VERSION}/stalwart-${arch}.tar.gz"
  tar -xzf "$tmp/s.tgz" -C "$tmp"
  install -m 0755 "$tmp/stalwart" "$bin"
  echo "installed stalwart $VERSION"
fi

env="$conf/stalwart.env"
if [ ! -e "$env" ]; then
  pw="$(head -c 24 /dev/urandom | base64 | tr -d '/+=' | head -c 24)"
  cat > "$env" <<ENV
# Stalwart service environment (C-43). Bootstrap admin until the setup wizard has written config.json.
STALWART_HOSTNAME=mail.hexbox.vn
# Web is published through Traefik on cenos (gitops apps/copilot mailWeb): links in OAuth / JMAP discovery use this.
STALWART_PUBLIC_URL=https://mail.hexbox.vn
STALWART_RECOVERY_ADMIN=admin:${pw}
# 8080 is taken by crowdsec on rvs; the setup / recovery UI listens here (reach it through an SSH tunnel).
STALWART_RECOVERY_MODE_PORT=18080
ENV
  echo "wrote $env (bootstrap admin password inside, root-readable only)"
fi
chown root:stalwart "$env"; chmod 0640 "$env"

cat > /etc/systemd/system/stalwart.service <<UNIT
[Unit]
Description=Stalwart mail server (C-43)
Conflicts=postfix.service sendmail.service exim4.service
After=network-online.target wg-quick@wg0.service
Wants=network-online.target

[Service]
Type=notify
LimitNOFILE=65536
KillMode=process
KillSignal=SIGINT
Restart=on-failure
RestartSec=5
EnvironmentFile=-$env
ExecStart=$bin --config=$conf/config.json
SyslogIdentifier=stalwart
User=stalwart
Group=stalwart
AmbientCapabilities=CAP_NET_BIND_SERVICE
MemoryHigh=500M
MemoryMax=700M
Nice=5

[Install]
WantedBy=multi-user.target
UNIT
systemctl daemon-reload
systemctl enable stalwart.service >/dev/null 2>&1
systemctl restart stalwart.service
sleep 3
systemctl is-active stalwart.service
ss -ltnp | grep -E 'stalwart' || true
REMOTE
