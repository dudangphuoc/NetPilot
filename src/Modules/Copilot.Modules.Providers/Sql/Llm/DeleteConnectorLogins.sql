-- copilot:query DeleteConnectorLogins :exec
-- The finished sign-in and any of the user's sign-ins that already expired.
DELETE FROM llm.connector_logins WHERE user_id = @user_id AND (id = @id OR expires_at < @now);
