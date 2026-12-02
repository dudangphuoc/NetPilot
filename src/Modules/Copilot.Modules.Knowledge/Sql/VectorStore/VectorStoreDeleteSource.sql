-- copilot:query VectorStoreDeleteSource :exec
DELETE FROM chunk_vectors WHERE workspace_id = @workspace_id AND source_id = @source_id;
