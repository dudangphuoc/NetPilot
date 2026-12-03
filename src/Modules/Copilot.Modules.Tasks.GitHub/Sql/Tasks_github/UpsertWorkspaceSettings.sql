-- copilot:query UpsertWorkspaceSettings :exec
INSERT INTO tasks_github.workspace_settings (workspace_id, mode, token, token_login, webhook_secret, key_version, updated_by, updated_at)
VALUES (@workspace_id, @mode, @token, @token_login, @webhook_secret, @key_version, @updated_by, @now)
ON CONFLICT (workspace_id) DO UPDATE SET mode = EXCLUDED.mode, token = EXCLUDED.token, token_login = EXCLUDED.token_login,
    webhook_secret = EXCLUDED.webhook_secret, key_version = EXCLUDED.key_version, updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at;
