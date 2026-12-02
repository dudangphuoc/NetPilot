-- copilot:query ContextInsertChunks :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
INSERT INTO knowledge.context_chunks (item_id, ordinal, text, text_hash, embedding)
SELECT @item_id, c.ordinal, c.text, c.text_hash, c.embedding::halfvec
FROM unnest(@ordinals::int[], @texts::text[], @text_hashes::text[], @embeddings::text[]) AS c(ordinal, text, text_hash, embedding);
