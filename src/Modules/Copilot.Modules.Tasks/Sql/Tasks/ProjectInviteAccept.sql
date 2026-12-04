-- copilot:query ProjectInviteAccept :exec
-- copilot:no-workspace marks one open invite as used by @user_id.
UPDATE tasks.project_invites SET accepted_at = @now, accepted_by = @user_id WHERE id = @id AND accepted_at IS NULL AND revoked_at IS NULL;
