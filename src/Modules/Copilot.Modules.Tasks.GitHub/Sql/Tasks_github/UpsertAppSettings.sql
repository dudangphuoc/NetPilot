-- copilot:query UpsertAppSettings :exec
INSERT INTO tasks_github.app_settings (id, private_key, webhook_secret, client_secret, key_version, updated_by, updated_at, app_id, client_id)
VALUES (1, @private_key, @webhook_secret, @client_secret, @key_version, @updated_by, @now, @app_id, @client_id)
ON CONFLICT (id) DO UPDATE SET private_key = EXCLUDED.private_key, webhook_secret = EXCLUDED.webhook_secret,
    client_secret = EXCLUDED.client_secret, key_version = EXCLUDED.key_version, updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at,
    app_id = EXCLUDED.app_id, client_id = EXCLUDED.client_id;
