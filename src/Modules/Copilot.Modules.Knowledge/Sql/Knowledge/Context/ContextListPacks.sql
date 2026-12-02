-- copilot:query ContextListPacks :many
-- Packs visible to the caller (C-56 D5) with live item, stale item and connector counts.
SELECT p.id, p.layer, p.workspace_id, p.owner_user_id, p.name, p.title, p.description, p.auto_inject, p.mcp_server, p.version, p.created_at, p.updated_at,
       (SELECT count(*)::int FROM knowledge.context_items i WHERE i.pack_id = p.id AND i.deleted_at IS NULL) AS items,
       (SELECT count(*)::int FROM knowledge.context_items i WHERE i.pack_id = p.id AND i.deleted_at IS NULL AND i.stale) AS stale_items,
       (SELECT count(*)::int FROM knowledge.connectors c WHERE c.context_pack_id = p.id AND c.deleted_at IS NULL) AS connectors
FROM knowledge.context_packs p
WHERE p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id) OR (p.layer = 'personal' AND p.workspace_id = @workspace_id AND p.owner_user_id = @user_id))
ORDER BY array_position(ARRAY['shared', 'workspace', 'personal'], p.layer), p.name COLLATE "C";
