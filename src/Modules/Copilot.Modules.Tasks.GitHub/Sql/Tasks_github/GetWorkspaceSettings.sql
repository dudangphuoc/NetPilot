-- copilot:query GetWorkspaceSettings :one
-- How the workspace reaches GitHub: the kind of its bound global connection (app | token); token secrets sealed for GlobalIntegrations.OwnerId.
SELECT g.kind AS mode, g.token, g.token_login, g.webhook_secret, g.key_version, g.updated_at
FROM tasks_github.project_bindings b JOIN tasks_github.global_connections g ON g.id = b.global_connection_id
WHERE b.workspace_id = @workspace_id;
