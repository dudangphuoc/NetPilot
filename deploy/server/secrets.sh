#!/usr/bin/env bash
# Create the copilot Secret ON THE SERVER with random values, once (never printed, never leaves the server).
set -euo pipefail
HOST="${COPILOT_HOST:-cenos}"
ssh "$HOST" bash -s <<'REMOTE'
set -euo pipefail
kubectl get ns copilot >/dev/null 2>&1 || kubectl create ns copilot >/dev/null
if kubectl -n copilot get secret copilot-env >/dev/null 2>&1; then echo "secret copilot-env exists (kept)"; exit 0; fi
kubectl -n copilot create secret generic copilot-env \
  --from-literal=db-password="$(openssl rand -hex 24)" \
  --from-literal=token-pepper="$(openssl rand -hex 32)" \
  --from-literal=secret-keys="1:$(openssl rand -base64 32)" >/dev/null
echo "secret copilot-env created"
REMOTE
