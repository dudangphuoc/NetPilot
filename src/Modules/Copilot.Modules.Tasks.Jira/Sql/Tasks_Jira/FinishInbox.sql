-- copilot:query FinishInbox :exec
-- Deletes the row unless a newer event for the issue arrived while it was processed; that one stays due.
WITH gone AS (
    DELETE FROM tasks_jira.inbox
    WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease AND received_at = @received_at RETURNING id)
UPDATE tasks_jira.inbox SET locked_at = NULL, lease_id = NULL
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease AND NOT EXISTS (SELECT 1 FROM gone);
