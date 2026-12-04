#!/usr/bin/env bash
# Shared by the CI job scripts (C-35). Each job syncs the checkout into its own persistent work tree under the cache
# so builds stay incremental and parallel jobs never share an obj/.
#   Env: COPILOT_CACHE (/cache), COPILOT_REGISTRY, COPILOT_PROMPTS (agentic-assistant SelfHosted dir)
set -euo pipefail
SRC="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"; JOB="${JOB:?job name}"
C="${COPILOT_CACHE:-$HOME/.cache/copilot-ci}"; REG="${COPILOT_REGISTRY:-ghcr.io/dudangphuoc/netpilot}"; PGTAG=age-1.6.0-rc0
AA="${COPILOT_PROMPTS:-$SRC/../agentic-assistant/src/be/AgenticAssistant.SelfHosted}"
IMG="copilot/ci:$(sha256sum "$SRC/deploy/ci/Dockerfile" | cut -c1-12)"; VGW=versity/versitygw:v1.0.16
T0=$(date +%s); step() { echo "== $1 (+$(( $(date +%s) - T0 ))s)"; }
# Every container of a job carries its label: a cancelled job leaves nothing running that could write the same obj/.
LABEL="copilot-ci-$JOB"; NETS=()
stop_all() { docker ps -aq --filter "label=$LABEL" | xargs -r docker rm -f >/dev/null 2>&1 || true; }
cleanup() { stop_all; for n in "${NETS[@]}"; do docker network rm "$n" >/dev/null 2>&1 || true; done; }
trap cleanup EXIT
trap 'exit 130' INT TERM
run() { docker run --rm --label "$LABEL" -v "$C:$C" -v "$SRC:/src:ro" -e NUGET_PACKAGES="$C/nuget" -e npm_config_cache="$C/npm" "$@"; }
pull() { docker image inspect "$1" >/dev/null 2>&1 || docker pull -q "$1" >/dev/null; }
toolbox() { docker image inspect "$IMG" >/dev/null 2>&1 || docker build -q -t "$IMG" "$SRC/deploy/ci" >/dev/null; }
sync_ws() {
  run "$IMG" sh -c "mkdir -p $C/ws/$1 && rsync -a --delete --exclude .git --exclude bin/ --exclude obj/ --exclude node_modules/ \
    --exclude /src/Hosts/Copilot.Server/wwwroot/chat/ --exclude /src/Hosts/Copilot.Server/wwwroot/projects/ \
    --exclude /src/Hosts/Copilot.Server/wwwroot/admin-dashboard/ --exclude /src/Hosts/Copilot.Server/wwwroot/landing/ /src/ $C/ws/$1/"
}
postgres_image() {
  docker image inspect "$REG/postgres:$PGTAG" >/dev/null 2>&1 || docker pull -q "$REG/postgres:$PGTAG" >/dev/null 2>&1 \
    || docker build -q -t "$REG/postgres:$PGTAG" "$SRC/deploy/infra/postgres" >/dev/null
}
