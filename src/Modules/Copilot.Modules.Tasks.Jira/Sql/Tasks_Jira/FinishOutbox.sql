-- copilot:query FinishOutbox :exec
-- Deletes the row when no newer change arrived during the push; otherwise only frees it so the newer change is pushed next.
WITH gone AS (
    DELETE FROM tasks_jira.outbox WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease AND version = @version RETURNING id)
UPDATE tasks_jira.outbox SET locked_at = NULL, lease_id = NULL
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease AND NOT EXISTS (SELECT 1 FROM gone);
