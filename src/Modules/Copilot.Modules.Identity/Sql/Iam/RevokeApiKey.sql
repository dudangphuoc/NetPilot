-- copilot:query RevokeApiKey :exec
-- copilot:no-workspace a user revokes their own key
UPDATE iam.api_keys SET revoked_at = @now WHERE id = @id AND user_id = @user_id AND revoked_at IS NULL;
