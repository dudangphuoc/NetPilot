#!/usr/bin/env bash
# Dev access to the prod Postgres: forwards 127.0.0.1:55432 → copilot/db through SSH (runs until Ctrl-C).
# The password stays on the server; read it into your shell when needed:
#   export PGPASSWORD="$(deploy/k3s/tunnel.sh --password)"
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
HOST="${COPILOT_HOST:?set COPILOT_HOST in deploy/ops.env}"
if [ "${1:-}" = "--password" ]; then ssh "$HOST" "kubectl -n copilot get secret copilot-env -o jsonpath='{.data.db-password}' | base64 -d"; exit 0; fi
# A port-forward left on the server by an earlier tunnel holds :55432 — kill whoever listens there first (kubectl
# hides its argv, so pkill -f cannot find it).
exec ssh -o ExitOnForwardFailure=yes -L 55432:127.0.0.1:55432 "$HOST" \
  "pid=\$(ss -ltnpH 'sport = :55432' | sed -n 's/.*pid=\([0-9]*\).*/\1/p' | head -1); [ -n \"\$pid\" ] && kill \$pid && sleep 1; exec kubectl -n copilot port-forward svc/db 55432:5432"
