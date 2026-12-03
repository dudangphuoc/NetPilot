-- copilot:query ClaimConnection :one
-- copilot:no-workspace background worker: one due (or requested) connection of any workspace whose lease is free or older than 10 minutes.
UPDATE tasks_jira.connections SET locked_at = @now, lease_id = @lease
WHERE id = (SELECT id FROM tasks_jira.connections
            WHERE ((enabled AND next_run_at <= @now) OR run_requested_at IS NOT NULL)
              AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
            ORDER BY coalesce(run_requested_at, next_run_at), id
            FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, run_requested_at;
