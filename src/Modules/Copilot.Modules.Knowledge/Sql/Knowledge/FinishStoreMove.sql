-- copilot:query FinishStoreMove :exec
-- Switches the workspace to the target and keeps the lease: the mover still clears the old store and then releases it
-- (ReleaseStoreLease); a new move cannot start until then.
UPDATE knowledge.workspace_stores
SET store_id = target_store_id, target_store_id = NULL, state = 'active', error = '', locked_at = @now, updated_at = @now
WHERE workspace_id = @workspace_id AND state = 'migrating' AND target_store_id = @target AND lease_id = @lease;
