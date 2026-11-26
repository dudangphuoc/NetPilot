#!/usr/bin/env bash
# Register a node's WireGuard public key with the hub: deploy/infra/add-peer.sh <public-key> <overlay-ip, e.g. 10.90.0.10>
# The hub re-reads its peer list every 2 s (copilot-net hub).
set -euo pipefail
PUB="${1:?node public key}"; IP="${2:?overlay ip 10.90.x.y}"
# Outside the LAN: INFRA_SSH=admin@45.119.212.162 INFRA_SSH_OPTS="-p 2224 -o HostKeyAlias=192.168.1.85" (frp → same machine).
SSH_TARGET="${INFRA_SSH:-admin@192.168.1.85}"; KEY="${INFRA_KEY:-$HOME/Server/id_ed25519_45.119.212.162_2224}"
# shellcheck disable=SC2086
ssh -o BatchMode=yes -o IdentitiesOnly=yes ${INFRA_SSH_OPTS:-} -i "$KEY" "$SSH_TARGET" "docker exec copilot-wg-hub sh -c \"grep -v ' $IP\$' /net/peers > /net/peers.new; echo '$PUB $IP' >> /net/peers.new; mv /net/peers.new /net/peers; cat /net/peers\""
