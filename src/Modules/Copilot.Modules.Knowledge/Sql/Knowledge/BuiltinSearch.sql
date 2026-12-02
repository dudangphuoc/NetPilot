-- copilot:query BuiltinSearch :many
-- Builtin store: nearest chunks of one workspace the caller may read (shared, their private documents, this thread's
-- attachments). Instance-wide chunks come from SearchInstanceChunks. One partition, iterative HNSW scan (database setting).
SELECT c.id AS chunk_id, c.source_id, c.ordinal, c.text, (1 - (c.embedding <=> @query::halfvec))::float8 AS score
FROM knowledge.chunk_vectors c
WHERE c.workspace_id = @workspace_id AND NOT c.instance_wide
  AND (c.owner_user_id IS NULL OR c.owner_user_id = @user_id)
  AND (c.thread_id IS NULL OR c.thread_id = @thread_id)
ORDER BY c.embedding <=> @query::halfvec
LIMIT @limit;
