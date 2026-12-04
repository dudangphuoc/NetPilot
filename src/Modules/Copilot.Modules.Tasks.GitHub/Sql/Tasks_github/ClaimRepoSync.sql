-- copilot:query ClaimRepoSync :one
-- copilot:no-workspace background worker: one repo due for reconciliation whose lease is free or older than 10 minutes (D10).
-- A repo of a workspace bound to a global connection is claimed only together with the connection lease, so one poller works
-- a connection at a time; a concurrent claim on the same connection re-checks the lease after the row lock and claims nothing.
WITH pick AS (
    SELECT r.id, b.global_connection_id
    FROM tasks_github.repos r
    LEFT JOIN tasks_github.project_bindings b ON b.workspace_id = r.workspace_id
    LEFT JOIN tasks_github.global_connections g ON g.id = b.global_connection_id
    WHERE r.next_sync_at <= @now AND (r.locked_at IS NULL OR r.locked_at < @now - interval '10 minutes')
      AND (g.id IS NULL OR g.poll_locked_at IS NULL OR g.poll_locked_at < @now - interval '10 minutes')
    ORDER BY r.next_sync_at, r.id FOR UPDATE OF r SKIP LOCKED LIMIT 1),
conn AS (
    UPDATE tasks_github.global_connections g SET poll_locked_at = @now, poll_lease_id = @lease
    FROM pick
    WHERE g.id = pick.global_connection_id AND (g.poll_locked_at IS NULL OR g.poll_locked_at < @now - interval '10 minutes')
    RETURNING g.id)
UPDATE tasks_github.repos r SET locked_at = @now, lease_id = @lease
FROM pick
WHERE r.id = pick.id AND (pick.global_connection_id IS NULL OR EXISTS (SELECT 1 FROM conn))
RETURNING r.id, r.workspace_id;
