-- copilot:query ClaimRepoSync :one
-- copilot:no-workspace background worker: one repo due for reconciliation whose lease is free or older than 10 minutes (D10).
UPDATE tasks_github.repos SET locked_at = @now, lease_id = @lease
WHERE id = (SELECT id FROM tasks_github.repos
            WHERE next_sync_at <= @now AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
            ORDER BY next_sync_at, id FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id;
