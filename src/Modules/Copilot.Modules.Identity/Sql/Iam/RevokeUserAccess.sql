-- copilot:query RevokeUserAccess :exec
-- copilot:no-workspace instance admins only: ends every sign-in session and API key of one user
WITH s AS (UPDATE iam.sessions SET revoked_at = @now WHERE user_id = @user_id AND revoked_at IS NULL)
UPDATE iam.api_keys SET revoked_at = @now WHERE user_id = @user_id AND revoked_at IS NULL;
