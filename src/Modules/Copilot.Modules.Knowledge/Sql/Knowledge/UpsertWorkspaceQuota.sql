-- copilot:query UpsertWorkspaceQuota :exec
INSERT INTO knowledge.workspace_quotas (workspace_id, max_chunks, max_pack_bytes) VALUES (@workspace_id, @max_chunks, @max_pack_bytes)
ON CONFLICT (workspace_id) DO UPDATE SET max_chunks = EXCLUDED.max_chunks, max_pack_bytes = EXCLUDED.max_pack_bytes;
