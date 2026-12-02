-- copilot:query DeleteConnectorSource :exec
-- Deletes a synced document only while it still belongs to @connector_id: a document detached by DeleteConnector(keep_sources)
-- during a mirror pass stays. 0 rows: nothing else is cleaned.
UPDATE knowledge.sources SET deleted_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND connector_id = @connector_id AND deleted_at IS NULL;
