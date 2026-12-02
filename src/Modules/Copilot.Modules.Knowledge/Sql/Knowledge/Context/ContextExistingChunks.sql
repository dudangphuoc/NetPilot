-- copilot:query ContextExistingChunks :many
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
SELECT DISTINCT ON (c.text_hash) c.text_hash, c.embedding::text AS embedding
FROM knowledge.context_chunks c
WHERE c.item_id = @item_id AND c.text_hash = ANY(@hashes)
ORDER BY c.text_hash;
