-- copilot:query SearchChunks :many
-- Nearest chunks by cosine similarity: the workspace knowledge base plus the given thread's own attachments.
SELECT c.id, c.source_id, s.name AS source_name, c.ordinal, c.text, (1 - (c.embedding <=> @query::vector))::float8 AS score
FROM knowledge.chunks c JOIN knowledge.sources s ON s.id = c.source_id AND s.deleted_at IS NULL
WHERE c.workspace_id = @workspace_id AND (c.thread_id IS NULL OR c.thread_id = @thread_id)
ORDER BY c.embedding <=> @query::vector LIMIT @limit;
