# Connector sidecar (C-36): JIT copilot-connector + the GitHub Copilot SDK native runtime (~360 MB). Two layers so the
# big, rarely changing part (SDK, gRPC, native runtime) is not pushed again on every commit. Loopback beside the server.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
RUN useradd -u 1654 -m app 2>/dev/null || true
WORKDIR /app
COPY native/ /app/
COPY app/ /app/
USER 1654
ENV ASPNETCORE_URLS=http://127.0.0.1:8092 DOTNET_CLI_TELEMETRY_OPTOUT=1 Connector__Home=/home/app/copilot
ENTRYPOINT ["dotnet", "/app/copilot-connector.dll"]
