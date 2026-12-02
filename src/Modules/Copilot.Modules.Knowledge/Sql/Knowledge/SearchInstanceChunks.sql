-- copilot:query SearchInstanceChunks :many
-- copilot:no-workspace instance-wide documents are searched from every workspace (C-48)
-- Instance-wide chunks are few: filter first, then an exact distance sort over that set.
WITH pool AS MATERIALIZED (
    SELECT c.id, c.source_id, c.ordinal, c.text, c.embedding
    FROM knowledge.chunk_vectors c
    WHERE c.instance_wide
      AND (c.owner_user_id IS NULL OR c.owner_user_id = @user_id)
      AND (c.thread_id IS NULL OR c.thread_id = @thread_id))
SELECT p.id, p.source_id, s.name AS source_name, p.ordinal, p.text, (1 - (p.embedding <=> @query::halfvec))::float8 AS score
FROM pool p JOIN knowledge.sources s ON s.id = p.source_id AND s.deleted_at IS NULL
ORDER BY p.embedding <=> @query::halfvec
LIMIT @limit;
