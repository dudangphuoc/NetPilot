-- copilot:query DeferStoreMove :exec
-- Sources are still being processed: shorten the lease so the move is claimed again in about 10 seconds.
UPDATE knowledge.workspace_stores SET locked_at = @now - interval '4 minutes 50 seconds'
WHERE workspace_id = @workspace_id AND state = 'migrating' AND target_store_id = @target AND lease_id = @lease;
