-- copilot:query GetConnectorLogin :one
SELECT id, device_code, key_version, interval_seconds, next_poll_at, expires_at
FROM llm.connector_logins WHERE id = @id AND user_id = @user_id;
