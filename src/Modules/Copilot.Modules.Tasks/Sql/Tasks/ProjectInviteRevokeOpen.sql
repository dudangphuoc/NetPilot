-- copilot:query ProjectInviteRevokeOpen :exec
-- copilot:no-workspace a new invite to the same email replaces the open ones, so only the latest link works.
UPDATE tasks.project_invites SET revoked_at = @now
WHERE project_id = @project_id AND lower(email) = lower(@email) AND accepted_at IS NULL AND revoked_at IS NULL;
