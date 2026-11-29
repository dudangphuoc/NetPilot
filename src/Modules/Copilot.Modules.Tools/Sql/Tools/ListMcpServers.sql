-- copilot:query ListMcpServers :many
SELECT id, name, url, auth_hint, updated_at FROM tools.mcp_servers
WHERE workspace_id = @workspace_id AND deleted_at IS NULL ORDER BY name;
