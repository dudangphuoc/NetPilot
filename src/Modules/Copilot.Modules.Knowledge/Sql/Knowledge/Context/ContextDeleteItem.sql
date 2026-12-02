-- copilot:query ContextDeleteItem :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Soft-deletes the item (C-56 D22); its chunks are deleted by ContextDeleteChunks in a later statement, which sees chunks committed meanwhile.
UPDATE knowledge.context_items SET deleted_at = @now, updated_at = @now
WHERE id = @id AND pack_id = @pack_id AND deleted_at IS NULL;
