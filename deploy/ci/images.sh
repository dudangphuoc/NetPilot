#!/usr/bin/env bash
# Build the prod images and push them to GHCR, tagged with the commit sha (caller is logged in to ghcr.io):
#   node + maf-runner (deploy/node/build.sh), sandbox; postgres only when its tag is not in the registry yet.
#   deploy/ci/images.sh <sha>      Env: COPILOT_REGISTRY (default ghcr.io/dudangphuoc/netpilot), COPILOT_CACHE
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; SHA="${1:?commit sha}"
REG="${COPILOT_REGISTRY:-ghcr.io/dudangphuoc/netpilot}"; C="${COPILOT_CACHE:-$HOME/.cache/copilot-ci}"; PGTAG=age-1.6.0-rc0
COPILOT_TAG="$SHA" COPILOT_BUILD_DIR="${RUNNER_TEMP:-$C}/copilot-build" COPILOT_NUGET_CACHE="$C/nuget" COPILOT_NPM_CACHE="$C/npm" \
  "$ROOT/deploy/node/build.sh" >/dev/null
nice -n 19 docker build -q -t "copilot/sandbox:$SHA" "$ROOT/deploy/infra/sandbox" >/dev/null
for img in node maf-runner sandbox; do
  docker tag "copilot/$img:$SHA" "$REG/$img:$SHA" && docker push -q "$REG/$img:$SHA"
done
if ! docker manifest inspect "$REG/postgres:$PGTAG" >/dev/null 2>&1; then
  docker image inspect "$REG/postgres:$PGTAG" >/dev/null 2>&1 || nice -n 19 docker build -q -t "$REG/postgres:$PGTAG" "$ROOT/deploy/infra/postgres" >/dev/null
  docker push -q "$REG/postgres:$PGTAG"
fi
