-- copilot:query ContextGetPack :one
-- One live pack by id with its counts; the caller checks ContextAccess on layer, workspace_id and owner_user_id (C-56 D5).
SELECT p.id, p.layer, p.workspace_id, p.owner_user_id, p.name, p.title, p.description, p.auto_inject, p.mcp_server, p.version, p.created_at, p.updated_at,
       (SELECT count(*)::int FROM knowledge.context_items i WHERE i.pack_id = p.id AND i.deleted_at IS NULL) AS items,
       (SELECT count(*)::int FROM knowledge.context_items i WHERE i.pack_id = p.id AND i.deleted_at IS NULL AND i.stale) AS stale_items,
       (SELECT count(*)::int FROM knowledge.connectors c WHERE c.context_pack_id = p.id AND c.deleted_at IS NULL) AS connectors
FROM knowledge.context_packs p
WHERE p.id = @id AND p.deleted_at IS NULL;
