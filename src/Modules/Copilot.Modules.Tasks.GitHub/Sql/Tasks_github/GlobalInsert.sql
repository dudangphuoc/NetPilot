-- copilot:query GlobalInsert :exec
-- copilot:no-workspace global connection of the instance.
INSERT INTO tasks_github.global_connections (id, name, kind, app_id, client_id, private_key, client_secret, token, token_login, webhook_secret,
    key_version, updated_by, updated_at)
VALUES (@id, @name, @kind, @app_id, @client_id, @private_key, @client_secret, @token, @token_login, @webhook_secret, @key_version, @updated_by, @now);
