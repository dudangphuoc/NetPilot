# Runtime image from a prebuilt publish folder (deploy/server/build.sh builds it on the server in a CPU-limited SDK
# container, then packs it here). Same layout as server.Dockerfile: /app/copilot-server, /app/copilot (CLI), /app/db.
FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled
WORKDIR /app
COPY out/ /app/
USER app
ENV Urls=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["/app/copilot-server"]
