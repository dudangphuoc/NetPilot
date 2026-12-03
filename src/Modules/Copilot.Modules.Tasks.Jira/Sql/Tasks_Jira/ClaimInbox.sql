-- copilot:query ClaimInbox :one
-- copilot:no-workspace background worker: the oldest due webhook row of any workspace whose lease is free or older than 10 minutes.
UPDATE tasks_jira.inbox SET locked_at = @now, lease_id = @lease
WHERE id = (SELECT id FROM tasks_jira.inbox
            WHERE next_at <= @now AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
            ORDER BY next_at, id
            FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, connection_id, jira_id, event, received_at, attempts, remote_updated;
