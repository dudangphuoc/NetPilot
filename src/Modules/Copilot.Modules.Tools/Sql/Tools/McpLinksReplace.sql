-- copilot:query McpLinksReplace :exec
-- The links of a workspace become exactly @server_ids, limited to live servers of the integrations workspace.
WITH gone AS (
    DELETE FROM tools.workspace_mcp_links WHERE workspace_id = @workspace_id AND NOT (mcp_server_id = ANY(@server_ids)) RETURNING 1)
INSERT INTO tools.workspace_mcp_links (workspace_id, mcp_server_id, created_by, created_at)
SELECT @workspace_id, s.id, @created_by, @now FROM tools.mcp_servers s
WHERE s.id = ANY(@server_ids) AND s.workspace_id = @global_workspace_id AND s.deleted_at IS NULL
ON CONFLICT (workspace_id, mcp_server_id) DO NOTHING;
