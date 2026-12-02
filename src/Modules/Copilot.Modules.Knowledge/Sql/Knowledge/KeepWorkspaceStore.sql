-- copilot:query KeepWorkspaceStore :exec
-- The workspace chose the store it already uses: clear a failed move; affects no row while a move is running or the old store of the last move is being cleared.
INSERT INTO knowledge.workspace_stores (workspace_id, store_id, state, updated_at)
VALUES (@workspace_id, @current, 'active', @now)
ON CONFLICT (workspace_id) DO UPDATE
SET state = 'active', target_store_id = NULL, error = '', locked_at = NULL, lease_id = NULL, updated_at = EXCLUDED.updated_at
WHERE knowledge.workspace_stores.state <> 'migrating' AND knowledge.workspace_stores.workspace_id = @workspace_id
  AND (knowledge.workspace_stores.lease_id IS NULL OR knowledge.workspace_stores.locked_at < @now - interval '5 minutes');
