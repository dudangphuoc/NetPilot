-- copilot:query HoldConnectorLease :exec
-- 0 rows: the lease was taken over or the connector was deleted; the run stops.
UPDATE knowledge.connectors SET locked_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease AND deleted_at IS NULL;
