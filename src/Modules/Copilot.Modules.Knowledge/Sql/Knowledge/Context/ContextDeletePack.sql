-- copilot:query ContextDeletePack :scalar
-- Soft-deletes the pack and its items (C-56 D22); ContextDeletePackChunks then removes their chunks in a later statement. Returns 1 when the pack was live.
WITH pack AS (
    UPDATE knowledge.context_packs SET deleted_at = @now, updated_at = @now
    WHERE id = @id AND workspace_id IS NOT DISTINCT FROM @workspace_id AND deleted_at IS NULL RETURNING id
), items AS (
    UPDATE knowledge.context_items SET deleted_at = @now, updated_at = @now
    WHERE pack_id IN (SELECT id FROM pack) AND deleted_at IS NULL RETURNING id
)
SELECT count(*)::int FROM pack;
