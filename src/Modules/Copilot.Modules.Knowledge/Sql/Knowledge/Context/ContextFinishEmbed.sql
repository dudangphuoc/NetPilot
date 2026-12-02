-- copilot:query ContextFinishEmbed :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Only when the item is still at the claimed version and claim (C-56 D11); 0 rows: the result is dropped.
UPDATE knowledge.context_items SET embed_status = 'ready', embed_error = '', locked_at = NULL
WHERE id = @id AND version = @version AND embed_status = 'processing' AND locked_at = @locked_at AND deleted_at IS NULL;
