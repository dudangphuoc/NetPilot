-- copilot:query SearchChunks :many
-- Nearest chunks the caller may read: the workspace's shared base, their private documents, this thread's
-- attachments and instance-wide documents (C-48). Iterative HNSW scan (database setting) keeps the filtered top-k complete; re-sorted after the scan.
WITH hits AS MATERIALIZED (
    SELECT c.id, c.source_id, c.ordinal, c.text, c.embedding <=> @query::vector AS distance
    FROM knowledge.chunks c
    WHERE (c.workspace_id = @workspace_id OR c.instance_wide)
      AND (c.owner_user_id IS NULL OR c.owner_user_id = @user_id)
      AND (c.thread_id IS NULL OR c.thread_id = @thread_id)
    ORDER BY c.embedding <=> @query::vector
    LIMIT @limit)
SELECT h.id, h.source_id, s.name AS source_name, h.ordinal, h.text, (1 - h.distance)::float8 AS score
FROM hits h JOIN knowledge.sources s ON s.id = h.source_id AND s.deleted_at IS NULL
ORDER BY h.distance;
