-- copilot:query SnapshotList :many
SELECT id, project_id, owner_user_id, layout_key, period_start, period_end, published_at, created_at
FROM tasks.report_snapshots
WHERE project_id IS NOT DISTINCT FROM @project_id::uuid AND owner_user_id IS NOT DISTINCT FROM @owner_user_id::uuid
ORDER BY period_end DESC, created_at DESC
LIMIT 200;
