#!/bin/bash
# Registers the runner once (registration token from deploy/infra/runner.sh), keeps its identity in /state, then runs.
set -euo pipefail
cd /home/runner
if [ -s /state/.runner ]; then
  cp -a /state/.runner /state/.credentials /state/.credentials_rsaparams .
else
  : "${RUNNER_TOKEN:?first start needs RUNNER_TOKEN (deploy/infra/runner.sh)}"
  ./config.sh --unattended --replace --url "$RUNNER_URL" --token "$RUNNER_TOKEN" --name "$RUNNER_NAME" \
    --labels "$RUNNER_LABELS" --work /home/runner/_work
  cp -a .runner .credentials .credentials_rsaparams /state/
fi
exec ./run.sh
