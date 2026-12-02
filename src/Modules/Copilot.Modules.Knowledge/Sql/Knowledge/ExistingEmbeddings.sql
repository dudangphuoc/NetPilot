-- copilot:query ExistingEmbeddings :many
-- Embeddings already stored in the workspace for these chunk texts (sha256), reused instead of embedding again.
SELECT DISTINCT ON (text_hash) text_hash, embedding::text AS embedding
FROM knowledge.chunk_vectors
WHERE workspace_id = @workspace_id AND text_hash = ANY(@hashes)
ORDER BY text_hash;
