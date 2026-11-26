#!/usr/bin/env bash
# CI gates, each in a throw-away container (2 CPUs, nice): web (npm ci, i18n, typecheck), buf lint, dotnet build + CodeGate.
#   deploy/ci/gates.sh         Env: COPILOT_CACHE (NuGet/npm caches, default ~/.cache/copilot-ci), COPILOT_BUILD_CPUS
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; CPUS="${COPILOT_BUILD_CPUS:-2}"; C="${COPILOT_CACHE:-$HOME/.cache/copilot-ci}"
mkdir -p "$C/nuget" "$C/npm"
echo "== web"
nice -n 19 docker run --rm --cpus="$CPUS" -v "$ROOT:/src" -v "$C/npm:/root/.npm" -w /src/web node:22-bookworm-slim sh -c \
  'npm ci --no-audit --no-fund --loglevel=error && node scripts/i18n-check.mjs && npx tsc --noEmit -p apps/devtools && npx tsc --noEmit -p apps/chat'
echo "== proto"
docker run --rm -v "$ROOT/proto:/workspace" -w /workspace bufbuild/buf:1.50.0 lint
echo "== dotnet build + CodeGate"
nice -n 19 docker run --rm --cpus="$CPUS" -v "$ROOT:/src" -v "$C/nuget:/root/.nuget/packages" -w /src \
  -e MSBUILDDISABLENODEREUSE=1 -e DOTNET_CLI_USE_MSBUILD_SERVER=0 -e UseSharedCompilation=false -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  mcr.microsoft.com/dotnet/sdk:11.0 sh -c 'dotnet build Copilot.slnx -m:1 -v q && dotnet tools/Copilot.CodeGate/bin/Debug/net11.0/copilot-codegate.dll .'
