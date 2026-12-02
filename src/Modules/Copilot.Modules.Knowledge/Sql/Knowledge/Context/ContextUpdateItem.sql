-- copilot:query ContextUpdateItem :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- requeue: title, summary or content changed, so the item is embedded again (C-56 D11).
UPDATE knowledge.context_items
SET path = @path, kind = @kind, kind_manual = @kind_manual, title = @title, summary = @summary, summary_manual = @summary_manual,
    summary_source_sha256 = @summary_source_sha256, content = @content, content_sha256 = @content_sha256, version = @version,
    external_version = @external_version, connector_id = @connector_id,
    embed_status = CASE WHEN @requeue THEN 'queued' ELSE embed_status END,
    embed_attempts = CASE WHEN @requeue THEN 0 ELSE embed_attempts END,
    embed_error = CASE WHEN @requeue THEN '' ELSE embed_error END,
    locked_at = CASE WHEN @requeue THEN NULL ELSE locked_at END,
    updated_at = @now
WHERE id = @id AND deleted_at IS NULL;
