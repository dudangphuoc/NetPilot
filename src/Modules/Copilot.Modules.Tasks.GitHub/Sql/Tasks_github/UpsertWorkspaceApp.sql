-- copilot:query UpsertWorkspaceApp :exec
INSERT INTO tasks_github.workspace_apps (workspace_id, app_id, client_id, private_key, webhook_secret, client_secret, key_version, updated_by, updated_at)
VALUES (@workspace_id, @app_id, @client_id, @private_key, @webhook_secret, @client_secret, @key_version, @updated_by, @now)
ON CONFLICT (workspace_id) DO UPDATE SET app_id = EXCLUDED.app_id, client_id = EXCLUDED.client_id, private_key = EXCLUDED.private_key,
    webhook_secret = EXCLUDED.webhook_secret, client_secret = EXCLUDED.client_secret, key_version = EXCLUDED.key_version,
    updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at;
