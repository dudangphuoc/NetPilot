-- copilot:query ConnectorSources :many
-- Live sources synced by a connector (sources_connector index), at most @limit.
SELECT id, external_id, version, document_sha256, status, file_id, created_by
FROM knowledge.sources
WHERE workspace_id = @workspace_id AND connector_id = @connector_id AND deleted_at IS NULL
ORDER BY id
LIMIT @limit;
