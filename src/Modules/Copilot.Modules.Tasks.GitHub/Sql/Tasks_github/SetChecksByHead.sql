-- copilot:query SetChecksByHead :exec
-- @event_at is the check suite's updated_at: an older or replayed suite does not overwrite a newer result (TASK-25).
UPDATE tasks_github.pull_requests SET checks = @checks, checks_at = @event_at, synced_at = @now
WHERE workspace_id = @workspace_id AND repo_id = @repo_id AND head_sha = @head_sha AND (checks_at IS NULL OR checks_at <= @event_at);
