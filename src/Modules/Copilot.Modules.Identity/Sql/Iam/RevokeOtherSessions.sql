-- copilot:query RevokeOtherSessions :exec
UPDATE iam.sessions SET revoked_at = @now WHERE user_id = @user_id AND id <> @keep_id AND revoked_at IS NULL;
