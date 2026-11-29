# CI toolbox (C-35): .NET 11 SDK + clang (Native AOT) + Node 22 + buf + rsync in one image, built once per change of
# this file on the runner (tag = hash of the file), so no job installs anything.
FROM node:22-bookworm-slim AS node
FROM bufbuild/buf:1.50.0 AS buf
FROM mcr.microsoft.com/dotnet/sdk:11.0
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev rsync && rm -rf /var/lib/apt/lists/*
COPY --from=node /usr/local/bin/node /usr/local/bin/node
COPY --from=node /usr/local/lib/node_modules /usr/local/lib/node_modules
RUN ln -s /usr/local/lib/node_modules/npm/bin/npm-cli.js /usr/local/bin/npm && ln -s /usr/local/lib/node_modules/npm/bin/npx-cli.js /usr/local/bin/npx
COPY --from=buf /usr/local/bin/buf /usr/local/bin/buf
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
