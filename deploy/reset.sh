#!/usr/bin/env bash
# Wipe the Copilot infra and this PC's node, then rebuild from scratch (C-27). DELETES the database, the hub's peers and
# this node's WireGuard key; other nodes must run deploy/node/init.sh again. Never touches other projects' containers.
#   deploy/reset.sh --yes [--keep-models] [--no-start] [overlay ip, default 10.90.0.10]
#   --keep-models   keep the Ollama volume (skips re-downloading ~6.5 GB)   --no-start   wipe only, do not set up again
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
YES=0; KEEP=0; START=1; IP=10.90.0.10
for a in "$@"; do case "$a" in --yes) YES=1;; --keep-models) KEEP=1;; --no-start) START=0;; -*) echo "unknown $a"; exit 2;; *) IP=$a;; esac; done
[ "$YES" = 1 ] || { echo "This deletes the Copilot database, WireGuard keys and node state. Re-run with --yes."; exit 2; }
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
SSH_TARGET="${INFRA_SSH:?set INFRA_SSH in deploy/ops.env}"; KEY="${INFRA_KEY:?set INFRA_KEY in deploy/ops.env}"
DIR="${INFRA_DIR:?set INFRA_DIR in deploy/ops.env}"
SSH=(ssh -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$SSH_TARGET")

echo "== node (this PC)"
if [ -f "$ROOT/deploy/node/.env" ]; then docker compose -f "$ROOT/compose.yaml" down -v --remove-orphans
else docker rm -f copilot-node 2>/dev/null || true; docker volume rm copilot-node_state 2>/dev/null || true; fi
rm -f "$ROOT/deploy/node/.env"

echo "== infra ($SSH_TARGET)"
"${SSH[@]}" "cd /d $DIR && set DOCKER_CONFIG=$DIR/.docker&& docker compose down --remove-orphans" || true
VOLS="copilot-infra_pg copilot-infra_wg-state copilot-infra_wg-net"; [ "$KEEP" = 1 ] || VOLS="$VOLS copilot-infra_ollama"
for v in $VOLS; do "${SSH[@]}" "docker volume rm $v" >/dev/null 2>&1 && echo "removed $v" || echo "absent  $v"; done
rm -f "$ROOT/deploy/infra/.env"
[ "$START" = 1 ] || { echo "wiped; set up again with deploy/infra/up.sh, deploy/node/init.sh, docker compose up -d"; exit 0; }

echo "== set up again"
"$ROOT/deploy/infra/up.sh"
"$ROOT/deploy/node/init.sh" "$IP"
docker image inspect "${COPILOT_IMAGE:-copilot/node:latest}" >/dev/null 2>&1 || "$ROOT/deploy/node/build.sh"
docker compose -f "$ROOT/compose.yaml" up -d
echo "done: http://127.0.0.1:${COPILOT_PORT:-8088}/chat/ — admin login in deploy/node/.env (COPILOT_ADMIN_EMAIL / _PASSWORD)"
