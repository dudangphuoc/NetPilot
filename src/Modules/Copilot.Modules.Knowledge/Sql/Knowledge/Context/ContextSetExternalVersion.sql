-- copilot:query ContextSetExternalVersion :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
UPDATE knowledge.context_items SET external_version = @external_version WHERE id = @id AND deleted_at IS NULL;
