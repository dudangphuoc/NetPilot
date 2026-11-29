#!/usr/bin/env bash
# Register a node's WireGuard public key with the hub: deploy/infra/add-peer.sh <public-key> <overlay-ip, e.g. 10.90.0.10>
# The hub re-reads its peer list every 2 s (copilot-net hub).
set -euo pipefail
PUB="${1:?node public key}"; IP="${2:?overlay ip 10.90.x.y}"
# Connection settings come from deploy/ops.env (see deploy/ops.env.example); INFRA_SSH_OPTS for a forwarded port.
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
SSH_TARGET="${INFRA_SSH:?set INFRA_SSH in deploy/ops.env}"; KEY="${INFRA_KEY:?set INFRA_KEY in deploy/ops.env}"
# shellcheck disable=SC2086
ssh -o BatchMode=yes -o IdentitiesOnly=yes ${INFRA_SSH_OPTS:-} -i "$KEY" "$SSH_TARGET" "docker exec copilot-wg-hub sh -c \"grep -v ' $IP\$' /net/peers > /net/peers.new; echo '$PUB $IP' >> /net/peers.new; mv /net/peers.new /net/peers; cat /net/peers\""
