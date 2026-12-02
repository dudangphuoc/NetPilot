-- copilot:query InsertChunks :exec
-- One batch of chunks of a source; each copies the source's thread, owner and instance-wide flag so search filters on chunks alone.
INSERT INTO knowledge.chunk_vectors (id, source_id, workspace_id, thread_id, owner_user_id, instance_wide, ordinal, text, text_hash, embedding, created_at)
SELECT c.id, s.id, s.workspace_id, s.thread_id, s.owner_user_id, s.instance_wide, c.ordinal, c.text, c.text_hash, c.embedding::halfvec, @now
FROM knowledge.sources s,
     unnest(@ids::uuid[], @ordinals::int[], @texts::text[], @text_hashes::text[], @embeddings::text[]) AS c(id, ordinal, text, text_hash, embedding)
WHERE s.workspace_id = @workspace_id AND s.id = @source_id AND s.deleted_at IS NULL;
