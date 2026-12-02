-- copilot:query MoveProgress :exec
-- Progress of a move; refreshes the lease. No row = the move was replaced, finished or taken over by another mover.
UPDATE knowledge.workspace_stores SET sources_done = @done, locked_at = @now, updated_at = @now
WHERE workspace_id = @workspace_id AND state = 'migrating' AND target_store_id = @target AND lease_id = @lease;
