#!/usr/bin/env bash
# One-time move of the old k3s database (StatefulSet postgres, pgvector only) into the new one (StatefulSet db, pgvector
# + AGE). Run while apps/copilot has serverReplicas: 0 and db-0 is Ready. The dump stays on the k3s host in /root/backups.
#   deploy/k3s/move-db.sh --yes        Env: COPILOT_HOST (ssh host, deploy/ops.env)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/deploy/ops.env" ] && . "$ROOT/deploy/ops.env"
[ "${1:-}" = "--yes" ] || { echo "Stops the old server and copies its database into db-0 (target must be empty). Re-run with --yes."; exit 2; }
ssh "${COPILOT_HOST:?set COPILOT_HOST in deploy/ops.env}" bash -s <<'REMOTE'
set -euo pipefail
NS="kubectl -n copilot"
$NS scale deploy/copilot --replicas=0 >/dev/null; $NS rollout status deploy/copilot --timeout=120s >/dev/null || true
$NS wait --for=condition=Ready pod/db-0 --timeout=300s >/dev/null
n=$($NS exec db-0 -- psql -U copilot -d copilot -tAc "select count(*) from pg_namespace where nspname = 'iam'")
[ "$n" = 0 ] || { echo "db-0 already has schema iam — not overwriting"; exit 1; }
mkdir -p /root/backups && f=/root/backups/copilot-$(date -u +%Y%m%d%H%M%S).dump
$NS exec postgres-0 -- pg_dump -U copilot -d copilot -Fc > "$f"
echo "dump $(du -h "$f" | cut -f1) → $f"
$NS exec -i db-0 -- pg_restore -U copilot -d copilot --no-owner --exit-on-error < "$f"
for q in "select count(*) from iam.users" "select count(*) from runs.runs"; do
  echo "$q: old=$($NS exec postgres-0 -- psql -U copilot -d copilot -tAc "$q") new=$($NS exec db-0 -- psql -U copilot -d copilot -tAc "$q")"
done
REMOTE
echo "done — set serverReplicas: 1 in gitops-org apps/copilot/values.yaml; delete the old StatefulSet postgres after checking"
