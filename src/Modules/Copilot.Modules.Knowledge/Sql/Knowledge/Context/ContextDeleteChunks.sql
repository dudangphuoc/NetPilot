-- copilot:query ContextDeleteChunks :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
DELETE FROM knowledge.context_chunks WHERE item_id = @item_id;
