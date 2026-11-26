#!/usr/bin/env bash
# One-time setup for the standalone laptop stack (deploy/local): random secrets and an admin in deploy/local/.env
# (chmod 600, gitignored). Kept when it exists. Then: deploy/node/build.sh && docker compose -f compose.local.yaml up -d
set -euo pipefail
ENV="$(cd "$(dirname "$0")" && pwd)/.env"
if [ -f "$ENV" ]; then echo "$ENV exists (kept)"; exit 0; fi
umask 077
{ echo "COPILOT_DB_PASSWORD=$(openssl rand -hex 24)"
  echo "COPILOT_TOKEN_PEPPER=$(openssl rand -hex 32)"
  echo "COPILOT_SECRET_KEYS=1:$(openssl rand -base64 32)"
  echo "COPILOT_PLUGIN_TOKEN=$(openssl rand -hex 32)"
  echo "COPILOT_ADMIN_EMAIL=admin@copilot.local"
  echo "COPILOT_ADMIN_PASSWORD=$(openssl rand -base64 18 | tr -d '/+=')"; } > "$ENV"
echo "wrote $ENV — sign in with COPILOT_ADMIN_EMAIL / COPILOT_ADMIN_PASSWORD from that file"
