-- copilot:query GetWorkspaceSettings :one
SELECT mode, token, token_login, webhook_secret, key_version, updated_at FROM tasks_github.workspace_settings WHERE workspace_id = @workspace_id;
