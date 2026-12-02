-- copilot:query GetConnectorSource :one
SELECT id, external_id, version, document_sha256, status, file_id, created_by
FROM knowledge.sources
WHERE workspace_id = @workspace_id AND connector_id = @connector_id AND external_id = @external_id AND deleted_at IS NULL;
