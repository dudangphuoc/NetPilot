-- copilot:query ReleaseConnectorPurge :exec
-- @done: a pass found no source left, the purge is over.
UPDATE knowledge.connectors SET purged_at = CASE WHEN @done THEN @now ELSE purged_at END, locked_at = NULL, lease_id = NULL
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease;
