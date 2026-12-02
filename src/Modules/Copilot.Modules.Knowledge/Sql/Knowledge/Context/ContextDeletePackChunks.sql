-- copilot:query ContextDeletePackChunks :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
DELETE FROM knowledge.context_chunks c
USING knowledge.context_items i
WHERE c.item_id = i.id AND i.pack_id = @pack_id AND i.deleted_at IS NOT NULL;
