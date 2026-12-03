-- copilot:query DeferOutbox :exec
-- A failed push (or a disabled feature) waits until @next_at; @attempts counts failures for the backoff.
UPDATE tasks_jira.outbox SET attempts = @attempts, next_at = @next_at, last_error = @error, locked_at = NULL, lease_id = NULL
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease;
