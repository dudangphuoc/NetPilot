-- copilot:query ContextFailEmbed :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- updated_at = now so the 5-minute retry of C-56 D11 counts from this failure.
UPDATE knowledge.context_items
SET embed_status = 'failed', embed_error = @error, embed_attempts = embed_attempts + 1, updated_at = @now, locked_at = NULL
WHERE id = @id AND embed_status = 'processing' AND locked_at = @locked_at;
