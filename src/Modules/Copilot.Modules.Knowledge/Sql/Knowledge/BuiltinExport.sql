-- copilot:query BuiltinExport :many
-- Builtin store: every chunk of a source with its embedding (halfvec → real[]), to rebuild a pack or move the source.
SELECT id, ordinal, text, text_hash, embedding::vector::real[] AS embedding
FROM knowledge.chunk_vectors
WHERE workspace_id = @workspace_id AND source_id = @source_id
ORDER BY ordinal;
