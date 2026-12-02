-- copilot:query ContextSearchChunks :many
-- Exact scan (no HNSW) of chunks of visible items (C-56 D5, D11); items whose embedding failed are left out.
SELECT i.id, p.layer, p.name AS pack, i.path, i.kind, i.title, i.summary, i.version, i.stale, c.text, (1 - (c.embedding <=> @query::halfvec))::float8 AS score
FROM knowledge.context_chunks c
JOIN knowledge.context_items i ON i.id = c.item_id
JOIN knowledge.context_packs p ON p.id = i.pack_id
WHERE i.deleted_at IS NULL AND i.embed_status <> 'failed' AND p.deleted_at IS NULL AND (p.layer = 'shared' OR (p.layer = 'workspace' AND p.workspace_id = @workspace_id) OR (p.layer = 'personal' AND p.workspace_id = @workspace_id AND p.owner_user_id = @user_id))
ORDER BY c.embedding <=> @query::halfvec
LIMIT @limit;
