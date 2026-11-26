# MAF runner (C-30): JIT .NET host for MAF agents that need non-AOT packages; agent assemblies go in /app/plugins.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
RUN useradd -u 1654 -m app 2>/dev/null || true
COPY runner/ /app/
WORKDIR /app
USER 1654
ENV ASPNETCORE_URLS=http://127.0.0.1:8091 DOTNET_CLI_TELEMETRY_OPTOUT=1 Runner__Plugins=/app/plugins
ENTRYPOINT ["dotnet", "/app/copilot-maf-runner.dll"]
