# WireGuard image for the infra hub (copilot-wg-hub 10.90.0.1, UDP 51830; C-27). Script copied from t-platform mlp-net.
FROM alpine:3.22
RUN apk add --no-cache wireguard-tools iproute2 wireguard-go iptables
COPY copilot-net.sh /usr/local/bin/copilot-net
RUN chmod +x /usr/local/bin/copilot-net
ENTRYPOINT ["copilot-net"]
