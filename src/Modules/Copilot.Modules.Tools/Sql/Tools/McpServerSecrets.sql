-- copilot:query McpServerSecrets :many
SELECT id, name, url, auth_secret, key_version, updated_at FROM tools.mcp_servers
WHERE workspace_id = @workspace_id AND deleted_at IS NULL ORDER BY name;
