-- copilot:query GetWorkspaceApp :one
SELECT app_id, client_id, private_key, webhook_secret, client_secret, key_version, updated_at FROM tasks_github.workspace_apps WHERE workspace_id = @workspace_id;
