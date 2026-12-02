-- copilot:query DeleteSourceChunks :exec
DELETE FROM knowledge.chunk_vectors WHERE workspace_id = @workspace_id AND source_id = @source_id;
