#!/usr/bin/env bash
# CD: write the new image tag into gitops-org apps/copilot/values.yaml; ArgoCD (app copilot) rolls it out on the k3s cluster.
#   GITOPS_TOKEN=… deploy/ci/release.sh <sha> "<commit subject>"
set -euo pipefail
SHA="${1:?commit sha}"; SUBJECT="${2:-}"; : "${GITOPS_TOKEN:?fine-grained PAT with contents:write on dudangphuoc/gitops-org}"
D=$(mktemp -d); trap 'rm -rf "$D"' EXIT
git clone -q --depth 1 "https://x-access-token:${GITOPS_TOKEN}@github.com/dudangphuoc/gitops-org.git" "$D/g"
V="$D/g/apps/copilot/values.yaml"
[ -f "$V" ] || { echo "gitops-org has no apps/copilot yet — skipping deploy"; exit 0; }
sed -i.bak -E "s/^  tag: \"[^\"]*\"(.*)$/  tag: \"$SHA\"\1/" "$V" && rm -f "$V.bak"
cd "$D/g"
git diff --quiet && { echo "apps/copilot already at $SHA"; exit 0; }
git -c user.name="netpilot-ci" -c user.email="netpilot-ci@users.noreply.github.com" commit -qam "🚀 deploy(copilot): ${SHA:0:7} — ${SUBJECT}"
git push -q origin HEAD:main && echo "gitops-org: apps/copilot → $SHA"
