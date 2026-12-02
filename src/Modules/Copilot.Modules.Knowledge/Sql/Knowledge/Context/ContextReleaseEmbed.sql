-- copilot:query ContextReleaseEmbed :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- The item changed while it was embedded without being queued again (kind only): queue it again under this claim.
UPDATE knowledge.context_items SET embed_status = 'queued', locked_at = NULL
WHERE id = @id AND embed_status = 'processing' AND locked_at = @locked_at;
