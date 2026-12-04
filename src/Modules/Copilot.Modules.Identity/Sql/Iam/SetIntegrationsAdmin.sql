-- copilot:query SetIntegrationsAdmin :exec
-- copilot:no-workspace instance admins only: lets a user manage the global Jira, GitHub and MCP connections (plan 13 D5, D14)
UPDATE iam.users SET integrations_admin = @value WHERE id = @id;
