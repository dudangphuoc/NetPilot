-- copilot:query McpServerNameTaken :scalar
SELECT EXISTS (SELECT 1 FROM tools.mcp_servers WHERE workspace_id = @workspace_id AND name = @name AND deleted_at IS NULL);
