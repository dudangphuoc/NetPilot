-- copilot:query UpdatePrDetail :exec
-- The reconciler read the live checks at @now, so a check_suite webhook older than that is stale.
UPDATE tasks_github.pull_requests SET mergeable = @mergeable, checks = @checks, checks_at = @now, synced_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND head_sha = @head_sha;
