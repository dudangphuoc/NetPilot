#!/usr/bin/env bash
# Build the node image on THIS machine (any PC with Docker): web apps in a node container, AOT publish in an SDK container
# (both --cpus limited, nice'd), then a small Debian image with WireGuard. Native architecture of the machine.
#   deploy/node/build.sh   → copilot/node:<tag> + copilot/maf-runner:<tag> (C-30)   Env: COPILOT_BUILD_CPUS (default 2),
#   COPILOT_TAG, COPILOT_BUILD_DIR, COPILOT_NUGET_CACHE, COPILOT_NPM_CACHE (CI points them at the runner cache),
#   COPILOT_BUILD_CONNECTOR=1 also builds copilot/connector (C-36; downloads the ~360 MB Copilot runtime once)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; CPUS="${COPILOT_BUILD_CPUS:-2}"
TAG="${COPILOT_TAG:-$(git -C "$ROOT" rev-parse --short HEAD 2>/dev/null || echo dev)}"
RID=linux-$( [ "$(uname -m)" = "arm64" ] || [ "$(uname -m)" = "aarch64" ] && echo arm64 || echo x64 )
W="${COPILOT_BUILD_DIR:-$HOME/.cache/copilot-build}"; NUGET="${COPILOT_NUGET_CACHE:-$W/nuget}"; NPM="${COPILOT_NPM_CACHE:-$W/npm}"
mkdir -p "$W/out" "$NUGET" "$NPM"; rm -rf "$W/out"/*
nice -n 19 docker run --rm --cpus="$CPUS" -v "$ROOT:/src" -v "$NPM:/root/.npm" -w /src/web node:22-bookworm-slim \
  sh -c 'npm ci --no-audit --no-fund --loglevel=error && node scripts/i18n-check.mjs && npx tsc --noEmit -p apps/admin-dashboard && npx vite build --config apps/admin-dashboard/vite.config.ts --logLevel warn && npx tsc --noEmit -p apps/chat && npx vite build --config apps/chat/vite.config.ts --logLevel warn && npx tsc --noEmit -p apps/tasks && npx vite build --config apps/tasks/vite.config.ts --logLevel warn && npx tsc --noEmit -p apps/landing && npx vite build --config apps/landing/vite.config.ts --logLevel warn' >&2
nice -n 19 docker run --rm --cpus="$CPUS" -v "$ROOT:/src:ro" -v "$W/out:/out" -v "$NUGET:/root/.nuget/packages" -w /tmp \
  -e CONNECTOR="${COPILOT_BUILD_CONNECTOR:-0}" -e MSBUILDDISABLENODEREUSE=1 -e DOTNET_CLI_USE_MSBUILD_SERVER=0 -e UseSharedCompilation=false -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e RID="$RID" \
  mcr.microsoft.com/dotnet/sdk:11.0 bash -c '
    set -e
    apt-get update -qq && apt-get install -y -qq --no-install-recommends clang zlib1g-dev rsync >/dev/null
    rsync -a --exclude bin/ --exclude obj/ --exclude node_modules/ --exclude tools/prototypes/ --exclude artifacts/ /src/ /tmp/src/
    cd /tmp/src
    dotnet publish src/Hosts/Copilot.Server -c Release -r $RID -m:1 -o /tmp/server -v q
    dotnet publish tools/Copilot.Cli -c Release -r $RID -m:1 -o /tmp/cli -v q
    [ "$CONNECTOR" != 1 ] || dotnet publish src/Hosts/Copilot.Connector -c Release -r $RID --self-contained false -m:1 -o /out/connector -v q
    cp /tmp/server/copilot-server /tmp/server/*.json /out/ && cp -r /tmp/server/wwwroot /out/
    cp /tmp/cli/copilot /out/copilot && cp -r db /out/db
    dotnet publish src/Hosts/Copilot.MafRunner -c Release -m:1 -o /out/runner -v q
    dotnet publish samples/Copilot.MafAgents.Samples -c Release -m:1 -o /tmp/samples -v q
    mkdir -p /out/runner/plugins && cp /tmp/samples/Copilot.MafAgents.Samples.dll /tmp/samples/Handlebars.dll /out/runner/plugins/' >&2
CTX="$W/ctx"; rm -rf "$CTX" && mkdir -p "$CTX" && cp -r "$W/out" "$CTX/out" && cp "$ROOT/deploy/node/node-entry.sh" "$CTX/"
nice -n 19 docker build -q -f "$ROOT/deploy/node/node.Dockerfile" -t "copilot/node:$TAG" -t copilot/node:latest "$CTX" >&2
RCTX="$W/rctx"; rm -rf "$RCTX" && mkdir -p "$RCTX" && cp -r "$W/out/runner" "$RCTX/runner"
nice -n 19 docker build -q -f "$ROOT/deploy/node/runner.Dockerfile" -t "copilot/maf-runner:$TAG" -t copilot/maf-runner:latest "$RCTX" >&2
if [ "${COPILOT_BUILD_CONNECTOR:-0}" = 1 ]; then
  KCTX="$W/kctx"; rm -rf "$KCTX" && mkdir -p "$KCTX/native" "$KCTX/app"
  rsync -a --exclude 'copilot-connector*' --exclude 'Copilot.Contracts*' "$W/out/connector/" "$KCTX/native/" && cp -p "$W/out/connector/"copilot-connector* "$W/out/connector/"Copilot.Contracts* "$KCTX/app/"
  nice -n 19 docker build -q -f "$ROOT/deploy/node/connector.Dockerfile" -t "copilot/connector:$TAG" -t copilot/connector:latest "$KCTX" >&2
fi
echo "copilot/node:$TAG"
