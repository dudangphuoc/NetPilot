-- copilot:query DeleteConnector :exec
-- @purge: the worker deletes the connector's sources afterwards (C-55 D14); otherwise they were detached first.
UPDATE knowledge.connectors SET deleted_at = @now, purge = @purge, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
