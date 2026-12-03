-- copilot:query UpdatePrDetail :exec
UPDATE tasks_github.pull_requests SET mergeable = @mergeable, checks = @checks, synced_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND head_sha = @head_sha;
