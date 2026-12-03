-- copilot:query SnapshotGet :one
SELECT id, project_id, owner_user_id, layout_key, period_start, period_end, published_at, created_at
FROM tasks.report_snapshots
WHERE id = @id;
