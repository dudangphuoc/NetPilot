-- copilot:query GlobalUpdate :scalar
-- copilot:no-workspace the caller passes the stored sealed values again when a secret is kept; the kind never changes.
UPDATE tasks_github.global_connections
SET name = @name, app_id = @app_id, client_id = @client_id, private_key = @private_key, client_secret = @client_secret, token = @token,
    token_login = @token_login, webhook_secret = @webhook_secret, poll_minutes = @poll_minutes, key_version = @key_version, updated_by = @updated_by,
    updated_at = @now
WHERE id = @id
RETURNING 1;
