-- copilot:query VectorStoreDropWorkspace :exec
DELETE FROM chunk_vectors WHERE workspace_id = @workspace_id;
