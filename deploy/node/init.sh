#!/usr/bin/env bash
# One-time setup of a node: deploy/node/.env (DB password shared with the infra, fresh pepper + SecretBox key), the node's
# WireGuard key (kept in the volume), its registration with the hub. Args: [overlay ip, default 10.90.0.10]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; ENV="$ROOT/deploy/node/.env"; IP="${1:-10.90.0.10}"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
SSH_TARGET="${INFRA_SSH:?set INFRA_SSH in deploy/ops.env}"; KEY="${INFRA_KEY:?set INFRA_KEY in deploy/ops.env}"
[ -f "$ROOT/deploy/infra/.env" ] || { echo "run deploy/infra/up.sh first (it creates deploy/infra/.env)"; exit 1; }
HUB=$(ssh -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$SSH_TARGET" "docker exec copilot-wg-hub cat /net/hub.pub" | tr -d '\r')
if [ ! -f "$ENV" ]; then
  umask 077
  { grep '^COPILOT_DB_PASSWORD=' "$ROOT/deploy/infra/.env"
    echo "COPILOT_TOKEN_PEPPER=$(openssl rand -hex 32)"
    echo "COPILOT_SECRET_KEYS=1:$(openssl rand -base64 32)"
    echo "COPILOT_PLUGIN_TOKEN=$(openssl rand -hex 32)"
    echo "COPILOT_WG_ADDR=$IP/16"; echo "COPILOT_WG_HUB_PUB=$HUB"
    echo "COPILOT_WG_HUB_ENDPOINT=${COPILOT_WG_HUB_ENDPOINT:?set COPILOT_WG_HUB_ENDPOINT in deploy/ops.env}"
    echo "COPILOT_ADMIN_EMAIL=${COPILOT_ADMIN_EMAIL:-admin@copilot.local}"; echo "COPILOT_ADMIN_NAME=Admin"
    echo "COPILOT_ADMIN_WORKSPACE=main"; echo "COPILOT_ADMIN_PASSWORD=$(openssl rand -base64 18 | tr -d '/+=')"; } > "$ENV"
  echo "wrote $ENV (admin password: COPILOT_ADMIN_PASSWORD in that file)"
else
  sed -i.bak "s|^COPILOT_WG_HUB_PUB=.*|COPILOT_WG_HUB_PUB=$HUB|" "$ENV" && rm -f "$ENV.bak"
  grep -q '^COPILOT_PLUGIN_TOKEN=' "$ENV" || echo "COPILOT_PLUGIN_TOKEN=$(openssl rand -hex 32)" >> "$ENV"
fi
PUB=$(docker compose -f "$ROOT/deploy/node/compose.yaml" --env-file "$ENV" run --rm --no-deps -T --entrypoint copilot-node copilot keygen | tail -1)
"$ROOT/deploy/infra/add-peer.sh" "$PUB" "$IP" >/dev/null
echo "node $IP registered with hub (node key $PUB)"
