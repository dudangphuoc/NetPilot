-- copilot:query VectorStoreExport :many
SELECT id, ordinal, text, text_hash, embedding::vector::real[] AS embedding
FROM chunk_vectors WHERE workspace_id = @workspace_id AND source_id = @source_id ORDER BY ordinal;
