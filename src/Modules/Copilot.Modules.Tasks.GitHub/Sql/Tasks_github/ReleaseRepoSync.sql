-- copilot:query ReleaseRepoSync :exec
-- Only the worker holding @lease frees the repo and sets its next due time.
UPDATE tasks_github.repos SET locked_at = NULL, lease_id = NULL, next_sync_at = @next_sync_at
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease;
