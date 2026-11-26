#!/usr/bin/env bash
# Install / update the NetPilot ARC runner scale set on cenos (deploy/k3s/runner-values.yaml).
# Needs Secret arc-systems/netpilot-runner-secret (key github_token: a fine-grained PAT on dudangphuoc/NetPilot with
# Administration read/write), created by hand on cenos — see cookbook/60-van-hanh/02-k3s-cenos.md.
set -euo pipefail
HOST="${COPILOT_HOST:-cenos}"; DIR="$(cd "$(dirname "$0")" && pwd)"
ssh "$HOST" "kubectl -n arc-systems get secret netpilot-runner-secret >/dev/null" \
  || { echo "missing Secret arc-systems/netpilot-runner-secret — create it first"; exit 1; }
scp -q "$DIR/runner-values.yaml" "$HOST:/tmp/netpilot-runner-values.yaml"
ssh "$HOST" 'KUBECONFIG=/etc/rancher/k3s/k3s.yaml helm upgrade --install netpilot-runner --namespace arc-systems \
  oci://ghcr.io/actions/actions-runner-controller-charts/gha-runner-scale-set --version 0.13.1 \
  -f /tmp/netpilot-runner-values.yaml >/dev/null && rm -f /tmp/netpilot-runner-values.yaml && kubectl -n arc-systems get autoscalingrunnerset netpilot-cenos'
