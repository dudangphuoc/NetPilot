-- copilot:query McpServerSecretsLinked :many
-- Global MCP servers a workspace links (plan 13 D17); each secret is still sealed for its own server id.
SELECT s.id, s.name, s.url, s.auth_secret, s.key_version, s.updated_at
FROM tools.workspace_mcp_links l JOIN tools.mcp_servers s ON s.id = l.mcp_server_id
WHERE l.workspace_id = @workspace_id AND s.workspace_id = @global_workspace_id AND s.deleted_at IS NULL ORDER BY s.name;
