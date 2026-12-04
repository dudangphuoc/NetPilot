-- copilot:query GetWorkspaceApp :one
-- The GitHub App of the global connection the workspace is bound to (plan 13 D13); secrets sealed for GlobalIntegrations.OwnerId.
SELECT g.app_id, g.client_id, g.private_key, g.webhook_secret, g.client_secret, g.key_version, g.updated_at
FROM tasks_github.project_bindings b JOIN tasks_github.global_connections g ON g.id = b.global_connection_id
WHERE b.workspace_id = @workspace_id AND g.kind = 'app';
