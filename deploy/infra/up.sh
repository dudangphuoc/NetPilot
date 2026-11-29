#!/usr/bin/env bash
# Deploy / update the infra stack on the infra host and pull the embedded models.
#   deploy/infra/up.sh            Env: INFRA_SSH, INFRA_KEY, INFRA_DIR from deploy/ops.env
# Secrets: deploy/infra/.env (gitignored) holds COPILOT_DB_PASSWORD; created once with a random value and copied over.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
SSH_TARGET="${INFRA_SSH:?set INFRA_SSH in deploy/ops.env}"; KEY="${INFRA_KEY:?set INFRA_KEY in deploy/ops.env}"
DIR="${INFRA_DIR:?set INFRA_DIR in deploy/ops.env}"
SSH=(ssh -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$SSH_TARGET")
ENV="$ROOT/deploy/infra/.env"
[ -f "$ENV" ] || { umask 077; printf 'COPILOT_DB_PASSWORD=%s\n' "$(openssl rand -hex 24)" > "$ENV"; }
# Docker Desktop's credential helper fails in a non-interactive SSH session; our commands use their own DOCKER_CONFIG
# without a helper (only public images are pulled). The machine's own Docker config is left alone.
"${SSH[@]}" "powershell -NoProfile -Command \"New-Item -ItemType Directory -Force -Path '$DIR/net','$DIR/.docker' | Out-Null; Set-Content -Path '$DIR/.docker/config.json' -Value '{}'\""
DOCKER="set DOCKER_CONFIG=$DIR/.docker&& docker"
scp -q -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$ROOT/deploy/infra/compose.yaml" "$ENV" "$SSH_TARGET:$DIR/"
scp -q -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$ROOT/deploy/infra/wg-hub/Dockerfile" "$ROOT/deploy/infra/wg-hub/copilot-net.sh" "$SSH_TARGET:$DIR/net/"
"${SSH[@]}" "powershell -NoProfile -Command \"New-Item -ItemType Directory -Force -Path '$DIR/sandbox','$DIR/postgres' | Out-Null\""
scp -q -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$ROOT/deploy/infra/postgres/Dockerfile" "$SSH_TARGET:$DIR/postgres/"
scp -q -o BatchMode=yes -o IdentitiesOnly=yes -i "$KEY" "$ROOT/deploy/infra/sandbox/Dockerfile" "$ROOT/deploy/infra/sandbox/requirements.txt" "$ROOT/deploy/infra/sandbox/app.py" "$SSH_TARGET:$DIR/sandbox/"
# BuildKit / compose pulls still call the helper → pre-pull with docker pull and build with the classic builder.
"${SSH[@]}" "$DOCKER pull -q pgvector/pgvector:pg17 && $DOCKER pull -q ollama/ollama:${OLLAMA_VERSION:-0.9.6} && $DOCKER pull -q alpine:3.22 && $DOCKER pull -q python:3.12-slim"
"${SSH[@]}" "cd /d $DIR && set DOCKER_BUILDKIT=0&& $DOCKER build -q -t copilot/net:infra net && $DOCKER build -q -t copilot/sandbox:infra sandbox && $DOCKER build -q -t copilot/postgres:age postgres && $DOCKER compose up -d --no-build"
for m in ${COPILOT_MODELS:-qwen3:8b bge-m3 qwen2.5vl:7b}; do "${SSH[@]}" "docker exec copilot-ollama ollama pull $m" | tail -1; done
echo "hub public key: $("${SSH[@]}" "docker exec copilot-wg-hub cat /net/hub.pub" | tr -d '\r')"
