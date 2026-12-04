#!/usr/bin/env bash
# CI (C-35), target ≤ 5 min on the infra runner. Builds stay incremental in two persistent work trees under the cache:
#   ws/aot: web → AOT publish (server, CLI) + JIT (MAF runner, connector) → images   ws/dbg: build → CodeGate, buf → scenarios
# The two run in parallel; images are pushed only when verification passed.
#   deploy/ci/pipeline.sh <sha> [--push]   Env: COPILOT_CACHE (/cache), COPILOT_PROMPTS (agentic-assistant SelfHosted dir)
set -euo pipefail
SRC="$(cd "$(dirname "$0")/../.." && pwd)"; SHA="${1:?commit sha}"; PUSH="${2:-}"
C="${COPILOT_CACHE:-$HOME/.cache/copilot-ci}"; REG="${COPILOT_REGISTRY:-ghcr.io/dudangphuoc/netpilot}"; PGTAG=age-1.6.0-rc0
AA="${COPILOT_PROMPTS:-$SRC/../agentic-assistant/src/be/AgenticAssistant.SelfHosted}"
T0=$(date +%s); step() { echo "== $1 (+$(( $(date +%s) - T0 ))s)"; }
IMG="copilot/ci:$(sha256sum "$SRC/deploy/ci/Dockerfile" | cut -c1-12)"
NET="copilot-ci-$$"; PG="copilot-ci-pg-$$"; OL="copilot-ci-ollama-$$"; S3="copilot-ci-s3-$$"; PW=$(openssl rand -hex 16)
VGW=versity/versitygw:v1.0.16
# Every container of a job carries this label: a cancelled job leaves nothing running that could write the same obj/.
LABEL=copilot-ci
stop_all() { docker ps -aq --filter "label=$LABEL" | xargs -r docker rm -f >/dev/null 2>&1 || true; }
cleanup() { stop_all; docker network rm "$NET" >/dev/null 2>&1 || true; }
trap cleanup EXIT
trap 'exit 130' INT TERM
stop_all
run() { docker run --rm --label "$LABEL" -v "$C:$C" -v "$SRC:/src:ro" -e NUGET_PACKAGES="$C/nuget" -e npm_config_cache="$C/npm" "$@"; }

step "toolbox $IMG"
docker image inspect "$IMG" >/dev/null 2>&1 || docker build -q -t "$IMG" "$SRC/deploy/ci" >/dev/null
step sync
run "$IMG" sh -c "for w in aot dbg; do mkdir -p $C/ws/\$w && rsync -a --delete --exclude .git --exclude bin/ --exclude obj/ \
  --exclude node_modules/ --exclude /src/Hosts/Copilot.Server/wwwroot/chat/ --exclude /src/Hosts/Copilot.Server/wwwroot/projects/ --exclude /src/Hosts/Copilot.Server/wwwroot/admin-dashboard/ --exclude /src/Hosts/Copilot.Server/wwwroot/landing/ /src/ $C/ws/\$w/; done"

verify() {
  docker network create "$NET" >/dev/null
  docker run -d --label "$LABEL" --name "$PG" --network "$NET" -e POSTGRES_USER=copilot -e POSTGRES_DB=copilot -e POSTGRES_PASSWORD="$PW" \
    "$REG/postgres:$PGTAG" postgres -c session_preload_libraries=age >/dev/null
  docker run -d --label "$LABEL" --name "$OL" --network "$NET" -v "$C/ollama:/root/.ollama" ollama/ollama:0.9.6 >/dev/null
  docker run -d --label "$LABEL" --name "$S3" --network "$NET" -e ROOT_ACCESS_KEY=copilotci -e ROOT_SECRET_KEY="$PW" "$VGW" posix /tmp >/dev/null
  run --cpus=4 -w "$C/ws/dbg" "$IMG" sh -c 'dotnet build Copilot.slnx -v q -nologo -clp:ErrorsOnly \
    && dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll . && (cd proto && buf lint)'
  echo "-- build + CodeGate + buf ok (+$(( $(date +%s) - T0 ))s)"
  until docker exec "$PG" pg_isready -U copilot -d copilot >/dev/null 2>&1; do sleep 1; done
  until docker exec "$OL" ollama list >/dev/null 2>&1; do sleep 1; done
  docker exec "$OL" ollama pull bge-m3 >/dev/null
  run --cpus=4 --network "$NET" -w "$C/ws/dbg" -v "$AA:/aa:ro" -e Knowledge__EmbeddingEndpoint="http://$OL:11434/v1" \
    -e Files__Store=s3 -e Files__S3__Endpoint="http://$S3:7070" -e Files__S3__AccessKey=copilotci -e Files__S3__SecretKey="$PW" "$IMG" \
    dotnet tools/Copilot.Scenarios/bin/Debug/net11.0/copilot-scenarios.dll /aa/Prompts \
    --pg "Host=$PG;Port=5432;Username=copilot;Password=$PW;Database=postgres" | grep -E '^FAIL|passed'
  [ "${PIPESTATUS[0]}" = 0 ]
}
docker image inspect "$REG/postgres:$PGTAG" >/dev/null 2>&1 || docker pull -q "$REG/postgres:$PGTAG" >/dev/null 2>&1 \
  || docker build -q -t "$REG/postgres:$PGTAG" "$SRC/deploy/infra/postgres" >/dev/null
docker image inspect ollama/ollama:0.9.6 >/dev/null 2>&1 || docker pull -q ollama/ollama:0.9.6 >/dev/null
docker image inspect "$VGW" >/dev/null 2>&1 || docker pull -q "$VGW" >/dev/null
step "verify (background) + web"
verify > "$C/verify-$$.log" 2>&1 & VERIFY=$!

run --cpus=4 -w "$C/ws/aot/web" "$IMG" sh -c 'h=$(sha256sum package-lock.json | cut -c1-16)
  [ "$(cat node_modules/.lockhash 2>/dev/null)" = "$h" ] || { npm ci --no-audit --no-fund --loglevel=error && echo "$h" > node_modules/.lockhash; }
  node scripts/i18n-check.mjs && node scripts/strip-comments.mjs --assert && node scripts/tasks-layout-check.mjs && node scripts/email-rule-check.mjs && node scripts/tasks-perm-check.mjs && npx tsc --noEmit -p apps/admin-dashboard && npx tsc --noEmit -p apps/chat && npx tsc --noEmit -p apps/tasks && npx tsc --noEmit -p apps/landing \
  && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel error && npx vite build --config apps/chat/vite.config.ts --logLevel error && npx vite build --config apps/tasks/vite.config.ts --logLevel error && npx vite build --config apps/landing/vite.config.ts --logLevel error'
step "AOT publish"
run --cpus=8 -w "$C/ws/aot" "$IMG" sh -c "rm -rf $C/out && \
  dotnet publish src/Hosts/Copilot.Server -c Release -r linux-x64 -o $C/out/server -v q -nologo -clp:ErrorsOnly && \
  dotnet publish tools/Copilot.Cli -c Release -r linux-x64 -o $C/out/cli -v q -nologo -clp:ErrorsOnly && \
  dotnet publish src/Hosts/Copilot.Connector -c Release -r linux-x64 --self-contained false -o $C/out/connector -v q -nologo -clp:ErrorsOnly && \
  dotnet publish src/Hosts/Copilot.MafRunner -c Release -o $C/out/runner -v q -nologo -clp:ErrorsOnly && \
  dotnet publish samples/Copilot.MafAgents.Samples -c Release -o $C/out/samples -v q -nologo -clp:ErrorsOnly && \
  rm -rf $C/ctx && mkdir -p $C/ctx/node/out $C/ctx/runner/runner/plugins $C/ctx/connector/native $C/ctx/connector/app && \
  rsync -a --exclude 'copilot-connector*' --exclude 'Copilot.Contracts*' $C/out/connector/ $C/ctx/connector/native/ && \
  cp -p $C/out/connector/copilot-connector* $C/out/connector/Copilot.Contracts* $C/ctx/connector/app/ && \
  cp $C/out/server/copilot-server $C/out/server/*.json $C/ctx/node/out/ && cp -r $C/out/server/wwwroot $C/ctx/node/out/ && \
  cp $C/out/cli/copilot $C/ctx/node/out/ && cp -r /src/db $C/ctx/node/out/db && cp /src/deploy/node/node-entry.sh $C/ctx/node/ && \
  cp -r $C/out/runner/. $C/ctx/runner/runner/ && cp $C/out/samples/Copilot.MafAgents.Samples.dll $C/out/samples/Handlebars.dll $C/ctx/runner/runner/plugins/"
step images
docker build -q -f "$SRC/deploy/node/node.Dockerfile" -t "$REG/node:$SHA" "$C/ctx/node" >/dev/null
docker build -q -f "$SRC/deploy/node/runner.Dockerfile" -t "$REG/maf-runner:$SHA" "$C/ctx/runner" >/dev/null
docker build -q -t "$REG/sandbox:$SHA" "$SRC/deploy/infra/sandbox" >/dev/null
docker build -q -f "$SRC/deploy/node/connector.Dockerfile" -t "$REG/connector:$SHA" "$C/ctx/connector" >/dev/null
# Smoke: the connector must load the native Copilot runtime (a missing library only shows at start).
KC=$(docker run -d --label "$LABEL" -e Connector__Token=ci "$REG/connector:$SHA")
for _ in $(seq 60); do docker logs "$KC" 2>&1 | grep -q "Copilot runtime started" && break; sleep 1; done
docker logs "$KC" 2>&1 | grep -q "Copilot runtime started" || { docker logs "$KC" 2>&1 | tail -20; echo "connector did not start"; exit 1; }
docker rm -f "$KC" >/dev/null
step "wait verify"
wait "$VERIFY" && rc=0 || rc=$?
cat "$C/verify-$$.log"; rm -f "$C/verify-$$.log"
[ "$rc" = 0 ] || [ "${SKIP_VERIFY:-}" = 1 ] || { echo "verification failed"; exit 1; }
if [ "$PUSH" = --push ]; then
  step push
  pids=(); for i in node maf-runner sandbox connector; do docker push -q "$REG/$i:$SHA" >/dev/null & pids+=($!); done
  docker manifest inspect "$REG/postgres:$PGTAG" >/dev/null 2>&1 || { docker push -q "$REG/postgres:$PGTAG" >/dev/null & pids+=($!); }
  for p in "${pids[@]}"; do wait "$p"; done
fi
step done
