-- copilot:query RevokeInvite :exec
UPDATE iam.invites SET revoked_at = @now WHERE workspace_id = @workspace_id AND code = @code AND revoked_at IS NULL;
