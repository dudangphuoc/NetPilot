-- copilot:query HandoverCloseOpenAccess :exec
-- copilot:no-workspace offboarding: revokes the open invites @user_id created and cancels their open join requests (plan 13 D18).
WITH i AS (
    UPDATE tasks.project_invites SET revoked_at = @now
    WHERE created_by = @user_id AND accepted_at IS NULL AND revoked_at IS NULL
)
UPDATE tasks.project_join_requests SET decision = 'cancelled', decided_at = @now
WHERE user_id = @user_id AND decided_at IS NULL;
