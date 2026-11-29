-- copilot:query SearchChunks :many
SELECT source_id, text, (1 - (embedding <=> @query::real[]::vector))::real AS score, embedding::real[] AS embedding
FROM mem.chunks
WHERE workspace_id = @workspace_id
ORDER BY embedding <=> @query::real[]::vector
LIMIT @top_k;
