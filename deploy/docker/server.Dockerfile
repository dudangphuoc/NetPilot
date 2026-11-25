# copilot-server + copilot CLI (Native AOT, linux) + migrations db/. Build (one image at a time, CLAUDE.md):
#   COMPOSE_BAKE=false docker compose -f deploy/compose/compose.yaml build server
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
RUN apt-get update && apt-get install -y --no-install-recommends clang zlib1g-dev && rm -rf /var/lib/apt/lists/*
ENV MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 UseSharedCompilation=false DOTNET_CLI_TELEMETRY_OPTOUT=1
WORKDIR /src
COPY . .
RUN nice -n 19 dotnet publish src/Hosts/Copilot.Server -c Release -m:1 -o /out \
 && nice -n 19 dotnet publish tools/Copilot.Cli -c Release -m:1 -o /out/cli \
 && cp /out/cli/copilot /out/copilot && rm -rf /out/cli /out/*.dbg /out/*.pdb \
 && cp -r db /out/db

FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled
WORKDIR /app
COPY --from=build /out /app
USER app
ENV Urls=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["/app/copilot-server"]
