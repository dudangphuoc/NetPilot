-- copilot:query SearchChunks :many
-- Nearest chunks of one workspace the caller may read: the shared base, their private documents and this thread's
-- attachments. Instance-wide chunks come from SearchInstanceChunks. One partition, iterative HNSW scan (database setting)
-- keeps the filtered top-k complete; re-sorted after the scan.
WITH hits AS MATERIALIZED (
    SELECT c.id, c.source_id, c.ordinal, c.text, c.embedding <=> @query::halfvec AS distance
    FROM knowledge.chunk_vectors c
    WHERE c.workspace_id = @workspace_id AND NOT c.instance_wide
      AND (c.owner_user_id IS NULL OR c.owner_user_id = @user_id)
      AND (c.thread_id IS NULL OR c.thread_id = @thread_id)
    ORDER BY c.embedding <=> @query::halfvec
    LIMIT @limit)
SELECT h.id, h.source_id, s.name AS source_name, h.ordinal, h.text, (1 - h.distance)::float8 AS score
FROM hits h JOIN knowledge.sources s ON s.id = h.source_id AND s.deleted_at IS NULL
ORDER BY h.distance;
