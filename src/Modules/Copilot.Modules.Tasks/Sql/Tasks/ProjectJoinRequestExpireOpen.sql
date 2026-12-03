-- copilot:query ProjectJoinRequestExpireOpen :exec
-- copilot:no-workspace closes the caller's request that ran out, so a new one may be sent.
UPDATE tasks.project_join_requests SET decided_at = @now, decision = 'expired'
WHERE project_id = @project_id AND user_id = @user_id AND decided_at IS NULL AND expires_at <= @now;
