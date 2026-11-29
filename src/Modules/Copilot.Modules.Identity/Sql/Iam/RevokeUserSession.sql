-- copilot:query RevokeUserSession :exec
UPDATE iam.sessions SET revoked_at = @now WHERE id = @id AND user_id = @user_id AND revoked_at IS NULL;
