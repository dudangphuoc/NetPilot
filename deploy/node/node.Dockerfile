# Copilot node image (C-27): AOT copilot-server + CLI + migrations + WireGuard client, runnable on any PC. Built by
# deploy/node/build.sh from a publish folder (out/) produced in a CPU-limited SDK container. Needs NET_ADMIN.
FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends wireguard-tools iproute2 util-linux ca-certificates libssl3 zlib1g tzdata \
 && rm -rf /var/lib/apt/lists/* && useradd --system --uid 1654 --no-create-home --shell /usr/sbin/nologin app
WORKDIR /app
COPY out/ /app/
COPY node-entry.sh /usr/local/bin/copilot-node
RUN chmod +x /usr/local/bin/copilot-node
ENV Urls=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["copilot-node"]
