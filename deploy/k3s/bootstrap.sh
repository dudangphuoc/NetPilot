#!/usr/bin/env bash
# One-time (idempotent) prod setup on the k3s host, run from a dev machine. Secrets are generated ON THE SERVER, never printed:
#   copilot-env  db-password, token-pepper, secret-keys (kept if present) + plugin-token (MAF runner, added if missing)
#   copilot-wg   WireGuard key of the prod pod (peer 10.90.0.100 of the infra hub → Ollama at home)
# Then registers that public key with the hub (deploy/infra/add-peer.sh) and prints the hub key for apps/copilot values.
#   deploy/k3s/bootstrap.sh            Env: COPILOT_HOST (ssh host, deploy/ops.env), COPILOT_PROD_IP (default 10.90.0.100)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
HOST="${COPILOT_HOST:?set COPILOT_HOST in deploy/ops.env}"; IP="${COPILOT_PROD_IP:-10.90.0.100}"
PUB=$(ssh "$HOST" bash -s <<'REMOTE'
set -euo pipefail
kubectl get ns copilot >/dev/null 2>&1 || kubectl create ns copilot >/dev/null
if ! kubectl -n copilot get secret copilot-env >/dev/null 2>&1; then
  kubectl -n copilot create secret generic copilot-env --from-literal=db-password="$(openssl rand -hex 24)" \
    --from-literal=token-pepper="$(openssl rand -hex 32)" --from-literal=secret-keys="1:$(openssl rand -base64 32)" >/dev/null
  echo "secret copilot-env created" >&2
fi
if [ -z "$(kubectl -n copilot get secret copilot-env -o jsonpath='{.data.plugin-token}')" ]; then
  kubectl -n copilot patch secret copilot-env --type merge -p "{\"stringData\":{\"plugin-token\":\"$(openssl rand -hex 32)\"}}" >/dev/null
  echo "plugin-token added to copilot-env" >&2
fi
if ! kubectl -n copilot get secret copilot-wg >/dev/null 2>&1; then
  key=$(wg genkey); kubectl -n copilot create secret generic copilot-wg --from-literal=private="$key" >/dev/null; unset key
  echo "secret copilot-wg created" >&2
fi
kubectl -n copilot get secret copilot-wg -o jsonpath='{.data.private}' | base64 -d | wg pubkey
REMOTE
)
"$ROOT/deploy/infra/add-peer.sh" "$PUB" "$IP" >/dev/null
echo "prod peer $IP registered with the hub (public key $PUB)"
HUB=$(grep '^COPILOT_WG_HUB_PUB=' "$ROOT/deploy/node/.env" 2>/dev/null | cut -d= -f2- || true)
echo "apps/copilot values: overlay.hubPublicKey: \"${HUB:-<run deploy/infra/up.sh to print it>}\""
