-- copilot:query McpLinksList :many
SELECT mcp_server_id FROM tools.workspace_mcp_links WHERE workspace_id = @workspace_id ORDER BY mcp_server_id;
