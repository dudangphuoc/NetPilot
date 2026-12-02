-- copilot:query ListChunks :many
SELECT id, ordinal, text, embedding::text AS embedding FROM knowledge.chunk_vectors
WHERE workspace_id = @workspace_id AND source_id = @source_id ORDER BY ordinal LIMIT @limit;
