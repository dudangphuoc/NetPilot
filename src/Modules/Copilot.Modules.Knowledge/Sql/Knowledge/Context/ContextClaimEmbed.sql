-- copilot:query ContextClaimEmbed :one
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- One item to embed (C-56 D11): queued, failed under 3 attempts and untouched for 5 minutes, or processing locked over 10 minutes ago.
-- Reclaiming an expired processing item counts as an attempt; an expired claim on its last attempt becomes failed instead.
WITH expired AS (
    UPDATE knowledge.context_items
    SET embed_status = 'failed', embed_error = 'embedding did not finish within 10 minutes', embed_attempts = embed_attempts + 1, locked_at = NULL, updated_at = @now
    WHERE deleted_at IS NULL AND embed_status = 'processing' AND locked_at < @now - interval '10 minutes' AND embed_attempts >= 2
    RETURNING id
)
UPDATE knowledge.context_items
SET embed_attempts = embed_attempts + CASE WHEN embed_status = 'processing' THEN 1 ELSE 0 END, embed_status = 'processing', locked_at = @now
WHERE id = (SELECT x.id FROM knowledge.context_items x
            WHERE x.deleted_at IS NULL
              AND (x.embed_status = 'queued'
                   OR (x.embed_status = 'failed' AND x.embed_attempts < 3 AND x.updated_at < @now - interval '5 minutes')
                   OR (x.embed_status = 'processing' AND x.embed_attempts < 2 AND x.locked_at < @now - interval '10 minutes'))
              AND x.id NOT IN (SELECT id FROM expired)
            ORDER BY x.updated_at
            FOR UPDATE SKIP LOCKED
            LIMIT 1)
RETURNING id, version, title, summary, content, locked_at;
