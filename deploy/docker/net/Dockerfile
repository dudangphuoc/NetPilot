# copilot-net — WireGuard spoke into the shared overlay 10.88.0.0/16 (same script as t-platform mlp-net, D-26 there).
FROM alpine:3.22
RUN apk add --no-cache wireguard-tools iproute2 wireguard-go iptables
COPY copilot-net.sh /usr/local/bin/copilot-net
RUN chmod +x /usr/local/bin/copilot-net
ENTRYPOINT ["copilot-net"]
