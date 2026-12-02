-- copilot:query PinDefaultStore :exec
-- copilot:no-workspace before the default store changes, workspaces that have sources and no row keep the old default
INSERT INTO knowledge.workspace_stores (workspace_id, store_id, state, updated_at)
SELECT DISTINCT src.workspace_id, d.id, 'active', @now
FROM knowledge.sources src
CROSS JOIN (SELECT id FROM knowledge.stores WHERE is_default AND deleted_at IS NULL AND workspace_id IS NULL) d
WHERE src.deleted_at IS NULL AND NOT src.instance_wide AND d.id <> @new_default
ON CONFLICT (workspace_id) DO NOTHING;
