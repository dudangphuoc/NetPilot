-- copilot:query SnapshotPrevious :one
SELECT data::text AS data
FROM tasks.report_snapshots
WHERE project_id IS NOT DISTINCT FROM @project_id::uuid AND owner_user_id IS NOT DISTINCT FROM @owner_user_id::uuid AND period_end < @period_start
ORDER BY period_end DESC, created_at DESC
LIMIT 1;
