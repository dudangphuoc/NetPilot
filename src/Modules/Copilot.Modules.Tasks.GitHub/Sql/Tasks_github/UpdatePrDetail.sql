-- copilot:query UpdatePrDetail :exec
-- @checks_at is taken before the reconciler asks GitHub for the checks (TASK-44): a check_suite webhook that lands after that moment is
-- newer than what was read and still applies; a webhook already stored with a later time keeps its checks.
UPDATE tasks_github.pull_requests SET mergeable = @mergeable, synced_at = @now,
    checks = CASE WHEN checks_at IS NULL OR checks_at <= @checks_at THEN @checks ELSE checks END,
    checks_at = CASE WHEN checks_at IS NULL OR checks_at <= @checks_at THEN @checks_at ELSE checks_at END
WHERE workspace_id = @workspace_id AND id = @id AND head_sha = @head_sha;
