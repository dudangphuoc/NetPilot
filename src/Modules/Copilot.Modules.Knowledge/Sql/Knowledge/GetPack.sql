-- copilot:query GetPack :one
SELECT content_hash, chunks, bytes, blob_key, content, created_at FROM knowledge.packs WHERE workspace_id = @workspace_id AND source_id = @source_id;
