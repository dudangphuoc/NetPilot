#!/usr/bin/env bash
# Apply deploy/k8s/copilot-k3s.yaml with an image tag from build.sh and wait for the rollout.
#   deploy/server/deploy.sh copilot/server:<tag> [domain]
set -euo pipefail
HOST="${COPILOT_HOST:-cenos}"; IMAGE="${1:?image tag from build.sh}"; DOMAIN="${2:-copilot.hexbox.vn}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
sed -e "s#__IMAGE__#$IMAGE#g" -e "s#__DOMAIN__#$DOMAIN#g" "$ROOT/deploy/k8s/copilot-k3s.yaml" | ssh "$HOST" 'kubectl apply -f - >/dev/null && kubectl -n copilot rollout status statefulset/postgres --timeout=180s && kubectl -n copilot rollout status deploy/copilot --timeout=300s'
