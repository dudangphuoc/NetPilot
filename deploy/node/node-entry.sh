#!/bin/sh
# copilot node entrypoint (C-27): optional WireGuard link to the infra hub, optional migrations, then copilot-server as
# the unprivileged `app` user. The private key lives in /state (volume) and never leaves the container.
#   keygen            → print this node's public key (register it: deploy/infra/add-peer.sh <key> <WG_ADDR ip>)
#   (default)         → WG_HUB_PUB + WG_HUB_ENDPOINT + WG_ADDR set: bring up wg0; COPILOT_MIGRATE=1: db apply;
#                       COPILOT_ADMIN_EMAIL + COPILOT_ADMIN_PASSWORD: seed the instance admin once; run server
#   WG_KEY_FILE       → use this key (k8s: a mounted Secret) instead of generating /state/wg.key
set -eu
KEY=${WG_KEY_FILE:-/state/wg.key}
if [ "$KEY" = /state/wg.key ]; then
  mkdir -p /state && chmod 700 /state
  [ -s "$KEY" ] || (umask 077 && wg genkey > "$KEY")
fi
PUB=$(wg pubkey < "$KEY")
if [ "${1:-}" = "keygen" ]; then echo "$PUB"; exit 0; fi
if [ -n "${WG_HUB_PUB:-}" ]; then
  : "${WG_ADDR:?set WG_ADDR, e.g. 10.90.0.10/16} ${WG_HUB_ENDPOINT:?set WG_HUB_ENDPOINT host:51830}"
  ip link del wg0 2>/dev/null || true
  ip link add wg0 type wireguard
  wg set wg0 private-key "$KEY" peer "$WG_HUB_PUB" endpoint "$WG_HUB_ENDPOINT" \
    allowed-ips "${WG_ALLOWED:-10.90.0.0/16,172.31.90.0/24,172.31.91.0/24}" persistent-keepalive 25
  ip addr replace "$WG_ADDR" dev wg0
  ip link set wg0 mtu "${WG_MTU:-1380}" up
  for net in $(echo "${WG_ALLOWED:-10.90.0.0/16,172.31.90.0/24,172.31.91.0/24}" | tr ',' ' '); do ip route replace "$net" dev wg0; done
  echo "copilot node: wg0 $WG_ADDR → $WG_HUB_ENDPOINT (pub $PUB)"
  (while true; do wg show wg0 latest-handshakes > /tmp/wg-status.new 2>/dev/null && chmod 644 /tmp/wg-status.new && mv /tmp/wg-status.new /tmp/wg-status; sleep 10; done) &
fi
if [ "${COPILOT_MIGRATE:-0}" = "1" ]; then
  n=0
  until setpriv --reuid=app --regid=app --init-groups /app/copilot db apply --db /app/db; do
    n=$((n + 1)); [ "$n" -ge 12 ] && { echo "migrations failed"; exit 1; }; echo "database not reachable yet, retrying in 5 s"; sleep 5
  done
fi
if [ -n "${COPILOT_ADMIN_EMAIL:-}" ] && [ -n "${COPILOT_ADMIN_PASSWORD:-}" ]; then
  out=$(setpriv --reuid=app --regid=app --init-groups /app/copilot admin bootstrap --email "$COPILOT_ADMIN_EMAIL" \
    --name "${COPILOT_ADMIN_NAME:-Admin}" --workspace "${COPILOT_ADMIN_WORKSPACE:-main}" 2>&1) && rc=0 || rc=$?
  if [ "$rc" = 0 ]; then echo "copilot node: admin $COPILOT_ADMIN_EMAIL created (workspace ${COPILOT_ADMIN_WORKSPACE:-main})"
  elif echo "$out" | grep -qE "IAM_ALREADY_BOOTSTRAPPED|already has users"; then echo "copilot node: instance already has users, admin seed skipped"
  else echo "$out" | grep -v "api key"; echo "admin bootstrap failed"; exit 1; fi
fi
exec setpriv --reuid=app --regid=app --init-groups --inh-caps=-all --bounding-set=-all /app/copilot-server "$@"
