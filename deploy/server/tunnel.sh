#!/usr/bin/env bash
# Dev access to the cluster Postgres: forwards 127.0.0.1:55432 → copilot/postgres through SSH (runs until Ctrl-C).
# The password stays on the server; read it into your shell when needed:
#   export PGPASSWORD="$(deploy/server/tunnel.sh --password)"
set -euo pipefail
HOST="${COPILOT_HOST:-cenos}"
if [ "${1:-}" = "--password" ]; then ssh "$HOST" "kubectl -n copilot get secret copilot-env -o jsonpath='{.data.db-password}' | base64 -d"; exit 0; fi
exec ssh -o ExitOnForwardFailure=yes -L 55432:127.0.0.1:55432 "$HOST" 'kubectl -n copilot port-forward svc/postgres 55432:5432'
