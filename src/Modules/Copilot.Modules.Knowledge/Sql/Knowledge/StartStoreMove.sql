-- copilot:query StartStoreMove :exec
-- Starts moving a workspace to @target; affects no row while a move is running or the old store of the last move is being cleared (KNOWLEDGE_STORE_BUSY).
INSERT INTO knowledge.workspace_stores (workspace_id, store_id, state, target_store_id, sources_total, sources_done, error, locked_at, updated_at)
VALUES (@workspace_id, @current, 'migrating', @target, @total, 0, '', NULL, @now)
ON CONFLICT (workspace_id) DO UPDATE
SET state = 'migrating', target_store_id = EXCLUDED.target_store_id, sources_total = EXCLUDED.sources_total, sources_done = 0, error = '',
    locked_at = NULL, lease_id = NULL, updated_at = EXCLUDED.updated_at
WHERE knowledge.workspace_stores.state <> 'migrating' AND knowledge.workspace_stores.workspace_id = @workspace_id
  AND (knowledge.workspace_stores.lease_id IS NULL OR knowledge.workspace_stores.locked_at < @now - interval '5 minutes');
