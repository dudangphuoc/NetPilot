#!/usr/bin/env bash
# Acceptance scenarios against a scratch Postgres (pgvector + AGE) in a private Docker network. Run after gates.sh
# (uses its build output). Prompts come from a checkout of agentic-assistant next to this repo.
#   deploy/ci/scenarios.sh [prompts-dir]      Env: COPILOT_PG_IMAGE (default ghcr.io/dudangphuoc/netpilot/postgres:age-1.6.0-rc0)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; CPUS="${COPILOT_BUILD_CPUS:-2}"
PROMPTS="${1:-$ROOT/../agentic-assistant/src/be/AgenticAssistant.SelfHosted/Prompts}"
IMG="${COPILOT_PG_IMAGE:-ghcr.io/dudangphuoc/netpilot/postgres:age-1.6.0-rc0}"
NET="copilot-ci-$$"; PG="copilot-ci-pg-$$"; OL="copilot-ci-ollama-$$"; PW=$(openssl rand -hex 16)
C="${COPILOT_CACHE:-$HOME/.cache/copilot-ci}"  # $C/ollama is created by dockerd (bind mount)
cleanup() { docker rm -f "$PG" "$OL" >/dev/null 2>&1 || true; docker network rm "$NET" >/dev/null 2>&1 || true; }
trap cleanup EXIT
docker image inspect "$IMG" >/dev/null 2>&1 || docker pull -q "$IMG" >/dev/null 2>&1 \
  || nice -n 19 docker build -q -t "$IMG" "$ROOT/deploy/infra/postgres" >/dev/null
docker network create "$NET" >/dev/null
docker run -d --name "$PG" --network "$NET" --cpus=1 -e POSTGRES_USER=copilot -e POSTGRES_DB=copilot -e POSTGRES_PASSWORD="$PW" \
  "$IMG" postgres -c session_preload_libraries=age >/dev/null
# Knowledge scenarios need the real bge-m3: Ollama on CPU, model kept in the cache between runs.
docker run -d --name "$OL" --network "$NET" --cpus=1 -v "$C/ollama:/root/.ollama" ollama/ollama:0.9.6 >/dev/null
for _ in $(seq 60); do docker exec "$PG" pg_isready -U copilot -d copilot >/dev/null 2>&1 && break; sleep 1; done
for _ in $(seq 30); do docker exec "$OL" ollama list >/dev/null 2>&1 && break; sleep 1; done
docker exec "$OL" ollama pull bge-m3 >/dev/null
nice -n 19 docker run --rm --cpus="$CPUS" --network "$NET" -v "$ROOT:/src" -v "$(cd "$PROMPTS/.." && pwd):/aa:ro" -w /src \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e Knowledge__EmbeddingEndpoint="http://$OL:11434/v1" mcr.microsoft.com/dotnet/sdk:11.0 \
  dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll "/aa/$(basename "$PROMPTS")" \
  --pg "Host=$PG;Port=5432;Username=copilot;Password=$PW;Database=postgres"
