-- copilot:query GlobalInsert :exec
-- copilot:no-workspace global connection of the instance; webhook_secret is NULL when the connection only polls.
INSERT INTO tasks_github.global_connections (id, name, kind, app_id, client_id, private_key, client_secret, token, token_login, webhook_secret,
    poll_minutes, key_version, updated_by, updated_at)
VALUES (@id, @name, @kind, @app_id, @client_id, @private_key, @client_secret, @token, @token_login, @webhook_secret, @poll_minutes, @key_version,
    @updated_by, @now);
