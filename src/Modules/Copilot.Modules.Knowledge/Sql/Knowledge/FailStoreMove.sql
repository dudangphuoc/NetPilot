-- copilot:query FailStoreMove :exec
-- Keeps target_store_id so the move can be retried with the same target.
UPDATE knowledge.workspace_stores SET state = 'failed', error = @error, locked_at = NULL, lease_id = NULL, updated_at = @now
WHERE workspace_id = @workspace_id AND state = 'migrating' AND target_store_id = @target AND lease_id = @lease;
