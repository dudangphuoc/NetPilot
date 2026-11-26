# Connector sidecar (C-36): AOT copilot-connector + the GitHub Copilot SDK native runtime (~360 MB). Two layers so the
# big, rarely changing native part is not pushed again on every commit. Listens on loopback beside copilot-server.
FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates libssl3 zlib1g \
 && rm -rf /var/lib/apt/lists/* && useradd --system --uid 1654 --create-home --shell /usr/sbin/nologin app
WORKDIR /app
COPY native/ /app/
COPY app/ /app/
USER 1654
ENV ASPNETCORE_URLS=http://127.0.0.1:8092 Connector__Home=/home/app/copilot
ENTRYPOINT ["/app/copilot-connector"]
