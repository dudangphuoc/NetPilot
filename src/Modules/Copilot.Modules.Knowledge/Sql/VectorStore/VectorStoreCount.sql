-- copilot:query VectorStoreCount :scalar
SELECT count(*) FROM chunk_vectors WHERE workspace_id = @workspace_id;
