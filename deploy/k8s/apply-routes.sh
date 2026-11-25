#!/usr/bin/env bash
# Usage: deploy/k8s/apply-routes.sh copilot.hexbox.vn [10.88.255.2]   (kubectl context = the hub cluster)
set -euo pipefail
DOMAIN="${1:?domain, e.g. copilot.hexbox.vn}"; IP="${2:-10.88.255.2}"
sed -e "s/__DOMAIN__/$DOMAIN/g" -e "s/__OVERLAY_IP__/$IP/g" "$(dirname "$0")/copilot-routes.yaml" | kubectl apply -f -
