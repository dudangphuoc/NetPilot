-- copilot:query DeleteMcpServer :exec
UPDATE tools.mcp_servers SET deleted_at = @now, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
