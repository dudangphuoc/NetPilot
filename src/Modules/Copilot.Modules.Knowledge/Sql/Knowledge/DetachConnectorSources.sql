-- copilot:query DetachConnectorSources :exec
-- Keeps the documents of a deleted connector as plain sources (external_id and version stay for reference).
UPDATE knowledge.sources SET connector_id = NULL
WHERE workspace_id = @workspace_id AND connector_id = @connector_id AND deleted_at IS NULL;
