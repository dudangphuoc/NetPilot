-- copilot:query VectorStoreInsertChunks :exec
-- One batch of chunks of a source; scope columns come from the source so search filters on chunks alone.
INSERT INTO chunk_vectors (id, source_id, workspace_id, thread_id, owner_user_id, instance_wide, ordinal, text, text_hash, embedding, created_at)
SELECT c.id, @source_id, @workspace_id, @thread_id::uuid, @owner_user_id::uuid, @instance_wide, c.ordinal, c.text, c.text_hash, c.embedding::halfvec, @now
FROM unnest(@ids::uuid[], @ordinals::int[], @texts::text[], @text_hashes::text[], @embeddings::text[]) AS c(id, ordinal, text, text_hash, embedding);
