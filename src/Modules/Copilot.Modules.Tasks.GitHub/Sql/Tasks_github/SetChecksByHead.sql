-- copilot:query SetChecksByHead :exec
UPDATE tasks_github.pull_requests SET checks = @checks, synced_at = @now
WHERE workspace_id = @workspace_id AND repo_id = @repo_id AND head_sha = @head_sha;
