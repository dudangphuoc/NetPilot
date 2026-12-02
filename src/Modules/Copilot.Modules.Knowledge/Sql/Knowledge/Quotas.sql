-- copilot:query Quotas :one
-- The instance default quota and the workspace's own quota (NULL when it has none).
SELECT q.max_chunks AS default_chunks, q.max_pack_bytes AS default_bytes, w.max_chunks AS workspace_chunks, w.max_pack_bytes AS workspace_bytes
FROM knowledge.quota_default q
LEFT JOIN knowledge.workspace_quotas w ON w.workspace_id = @workspace_id
WHERE q.id = 1;
