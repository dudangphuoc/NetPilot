-- copilot:query RunMcpItems :many
-- Context items bound to these MCP servers by name (C-56 D15, D19), from packs the caller can see (D5); stale items included.
-- Content is read only when the server's whole set fits in @max_chars (3 x mcp_tokens): otherwise the block is an index and content stays ''.
SELECT id, uri, layer, mcp_server, path, kind, title, summary, content, whole, server_total
FROM (
    SELECT i.id, 'context://' || p.layer || '/' || p.name || '/' || i.path AS uri, p.layer, p.mcp_server, i.path, i.kind, i.title, i.summary,
           CASE WHEN sum(char_length(i.content)) OVER (PARTITION BY p.mcp_server) <= @max_chars THEN i.content ELSE '' END AS content,
           sum(char_length(i.content)) OVER (PARTITION BY p.mcp_server) <= @max_chars AS whole,
           count(*) OVER (PARTITION BY p.mcp_server) AS server_total,
           row_number() OVER (PARTITION BY p.mcp_server ORDER BY i.path COLLATE "C", p.layer, p.name COLLATE "C") AS position
    FROM knowledge.context_packs p
    JOIN knowledge.context_items i ON i.pack_id = p.id AND i.deleted_at IS NULL
    WHERE p.mcp_server = ANY(@servers::text[])
      AND p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id::uuid)
           OR (p.layer = 'personal' AND p.workspace_id = @workspace_id::uuid AND p.owner_user_id = @user_id))) ranked
WHERE position <= @limit
ORDER BY mcp_server, path COLLATE "C", uri COLLATE "C";
