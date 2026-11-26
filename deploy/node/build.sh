#!/usr/bin/env bash
# Build the node image on THIS machine (any PC with Docker): web apps in a node container, AOT publish in an SDK container
# (both --cpus limited, nice'd), then a small Debian image with WireGuard. Native architecture of the machine.
#   deploy/node/build.sh   → copilot/node:<tag> + copilot/maf-runner:<tag> (C-30)   Env: COPILOT_BUILD_CPUS (default 2)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; CPUS="${COPILOT_BUILD_CPUS:-2}"
TAG="${COPILOT_TAG:-$(git -C "$ROOT" rev-parse --short HEAD 2>/dev/null || echo dev)}"
RID=linux-$( [ "$(uname -m)" = "arm64" ] || [ "$(uname -m)" = "aarch64" ] && echo arm64 || echo x64 )
W="${COPILOT_BUILD_DIR:-$HOME/.cache/copilot-build}"; mkdir -p "$W/out" "$W/nuget" "$W/npm"; rm -rf "$W/out"/*
nice -n 19 docker run --rm --cpus="$CPUS" -v "$ROOT:/src" -v "$W/npm:/root/.npm" -w /src/web node:22-bookworm-slim \
  sh -c 'npm ci --no-audit --no-fund --loglevel=error && node scripts/i18n-check.mjs && npx tsc --noEmit -p apps/devtools && npx vite build --config apps/devtools/vite.config.ts --logLevel warn && npx tsc --noEmit -p apps/chat && npx vite build --config apps/chat/vite.config.ts --logLevel warn' >&2
nice -n 19 docker run --rm --cpus="$CPUS" -v "$ROOT:/src:ro" -v "$W/out:/out" -v "$W/nuget:/root/.nuget/packages" -w /tmp \
  -e MSBUILDDISABLENODEREUSE=1 -e DOTNET_CLI_USE_MSBUILD_SERVER=0 -e UseSharedCompilation=false -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e RID="$RID" \
  mcr.microsoft.com/dotnet/sdk:11.0 bash -c '
    set -e
    apt-get update -qq && apt-get install -y -qq --no-install-recommends clang zlib1g-dev rsync >/dev/null
    rsync -a --exclude bin/ --exclude obj/ --exclude node_modules/ --exclude tools/prototypes/ --exclude artifacts/ /src/ /tmp/src/
    cd /tmp/src
    dotnet publish src/Hosts/Copilot.Server -c Release -r $RID -m:1 -o /tmp/server -v q
    dotnet publish tools/Copilot.Cli -c Release -r $RID -m:1 -o /tmp/cli -v q
    cp /tmp/server/copilot-server /tmp/server/*.json /out/ && cp -r /tmp/server/wwwroot /out/
    cp /tmp/cli/copilot /out/copilot && cp -r db /out/db
    dotnet publish src/Hosts/Copilot.MafRunner -c Release -m:1 -o /out/runner -v q
    dotnet publish samples/Copilot.MafAgents.Samples -c Release -m:1 -o /tmp/samples -v q
    mkdir -p /out/runner/plugins && cp /tmp/samples/Copilot.MafAgents.Samples.dll /tmp/samples/Handlebars.dll /out/runner/plugins/' >&2
CTX="$W/ctx"; rm -rf "$CTX" && mkdir -p "$CTX" && cp -r "$W/out" "$CTX/out" && cp "$ROOT/deploy/docker/node-entry.sh" "$CTX/"
nice -n 19 docker build -q -f "$ROOT/deploy/docker/node.Dockerfile" -t "copilot/node:$TAG" -t copilot/node:latest "$CTX" >&2
RCTX="$W/rctx"; rm -rf "$RCTX" && mkdir -p "$RCTX" && cp -r "$W/out/runner" "$RCTX/runner"
nice -n 19 docker build -q -f "$ROOT/deploy/docker/runner.Dockerfile" -t "copilot/maf-runner:$TAG" -t copilot/maf-runner:latest "$RCTX" >&2
echo "copilot/node:$TAG"
