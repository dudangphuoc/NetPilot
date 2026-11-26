#!/usr/bin/env bash
# Build DevTools (Vite, node container) and copilot-server (AOT, linux-x64) ON THE SERVER, load into k3s.
#   deploy/server/build.sh            → prints the image tag (copilot/server:<git-short-sha or timestamp>)
# Env: COPILOT_HOST (ssh alias, default cenos), COPILOT_BUILD_CPUS (default 2: the cluster runs other services).
set -euo pipefail
HOST="${COPILOT_HOST:-cenos}"; CPUS="${COPILOT_BUILD_CPUS:-2}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
TAG="${COPILOT_TAG:-$(git -C "$ROOT" rev-parse --short HEAD 2>/dev/null || echo dev)-$(date -u +%Y%m%d%H%M%S)}"
SRC=/root/copilot-build/src
ssh "$HOST" "mkdir -p $SRC"
rsync -az --delete --exclude bin/ --exclude obj/ --exclude artifacts/ --exclude tools/prototypes/ --exclude .git/ \
  --exclude node_modules/ --exclude '**/.env' --exclude .idea/ --exclude .claude/ "$ROOT/" "$HOST:$SRC/" >&2
ssh "$HOST" bash -s -- "$TAG" "$CPUS" >&2 <<'REMOTE'
set -euo pipefail
TAG=$1; CPUS=$2; W=/root/copilot-build
rm -rf "$W/out" && mkdir -p "$W/out" "$W/nuget" "$W/npm"
docker run --rm --cpus="$CPUS" -v "$W/src:/src" -v "$W/npm:/root/.npm" -w /src/web node:22-bookworm-slim \
  sh -c 'npm ci --no-audit --no-fund --loglevel=error && npx tsc --noEmit -p apps/devtools && npx vite build --config apps/devtools/vite.config.ts --logLevel warn && npx tsc --noEmit -p apps/chat && npx vite build --config apps/chat/vite.config.ts --logLevel warn'
docker run --rm --cpus="$CPUS" -v "$W/src:/src" -v "$W/out:/out" -v "$W/nuget:/root/.nuget/packages" -w /src \
  -e MSBUILDDISABLENODEREUSE=1 -e DOTNET_CLI_USE_MSBUILD_SERVER=0 -e UseSharedCompilation=false -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  mcr.microsoft.com/dotnet/sdk:11.0 bash -c '
    set -e
    (command -v clang >/dev/null || (apt-get update -qq && apt-get install -y -qq --no-install-recommends clang zlib1g-dev >/dev/null))
    dotnet publish src/Hosts/Copilot.Server -c Release -r linux-x64 -m:1 -o /tmp/server -v q
    dotnet publish tools/Copilot.Cli -c Release -r linux-x64 -m:1 -o /tmp/cli -v q
    cp /tmp/server/copilot-server /tmp/server/*.json /out/ && cp -r /tmp/server/wwwroot /out/ 2>/dev/null || true
    cp /tmp/cli/copilot /out/copilot && cp -r db /out/db'
mkdir -p "$W/ctx" && rm -rf "$W/ctx/out" && cp -r "$W/out" "$W/ctx/out"
docker build -q -f "$W/src/deploy/docker/server.runtime.Dockerfile" -t "copilot/server:$TAG" "$W/ctx" >/dev/null
docker save "copilot/server:$TAG" | k3s ctr -n k8s.io images import - >/dev/null
echo "loaded copilot/server:$TAG"
REMOTE
echo "copilot/server:$TAG"
