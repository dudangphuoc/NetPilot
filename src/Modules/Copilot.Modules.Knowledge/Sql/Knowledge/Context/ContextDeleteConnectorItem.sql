-- copilot:query ContextDeleteConnectorItem :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Soft-deletes one item the connector owns; its chunks are deleted by ContextDeleteChunks in a later statement.
UPDATE knowledge.context_items SET deleted_at = @now, updated_at = @now
WHERE id = @id AND pack_id = @pack_id AND connector_id = @connector_id AND deleted_at IS NULL;
