#!/usr/bin/env bash
# Install / update the self-hosted CI runner on the infra machine (deploy/infra/runner/). A one-hour registration
# token is fetched with the gh CLI of this machine (repo admin) and used only on the first start.
#   deploy/infra/runner.sh      Env: INFRA_SSH, INFRA_SSH_OPTS, INFRA_KEY, INFRA_DIR (as deploy/infra/up.sh)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
SSH_TARGET="${INFRA_SSH:?set INFRA_SSH in deploy/ops.env}"; KEY="${INFRA_KEY:?set INFRA_KEY in deploy/ops.env}"
DIR="${INFRA_DIR:?set INFRA_DIR in deploy/ops.env}"
# shellcheck disable=SC2206
OPTS=(-o BatchMode=yes -o IdentitiesOnly=yes ${INFRA_SSH_OPTS:-} -i "$KEY")
SCP_OPTS=("${OPTS[@]/-p/-P}")
DOCKER="set DOCKER_CONFIG=$DIR/.docker&& docker"
TOKEN=$(gh api -X POST repos/${COPILOT_GITHUB_REPO:?set COPILOT_GITHUB_REPO in deploy/ops.env}/actions/runners/registration-token --jq .token)
ssh "${OPTS[@]}" "$SSH_TARGET" "powershell -NoProfile -Command \"New-Item -ItemType Directory -Force -Path '$DIR/runner','$DIR/.docker' | Out-Null; if (!(Test-Path '$DIR/.docker/config.json')) { Set-Content -Path '$DIR/.docker/config.json' -Value '{}' }\""
scp -q "${SCP_OPTS[@]}" "$ROOT/deploy/infra/runner/compose.yaml" "$ROOT/deploy/infra/runner/entry.sh" "$SSH_TARGET:$DIR/runner/"
ssh "${OPTS[@]}" "$SSH_TARGET" "$DOCKER pull -q docker:27-dind && $DOCKER pull -q ghcr.io/actions/actions-runner:latest && cd /d $DIR/runner && set RUNNER_TOKEN=$TOKEN&& $DOCKER compose up -d --no-build"
echo "runner started on the infra machine (label netpilot-infra)"
