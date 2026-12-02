-- copilot:query InsertConnectorSource :exec
-- A new document of a live connector; its scope follows the connector (private → owner, instance → instance_wide) and the file
-- belongs to the connector's creator (C-55 D2). 0 rows: the document exists already (concurrent sync) or the connector is gone.
INSERT INTO knowledge.sources (id, workspace_id, thread_id, file_id, name, media_type, status, created_by, created_at, updated_at, owner_user_id,
                               instance_wide, connector_id, external_id, version, document_sha256)
SELECT @id, c.workspace_id, NULL, @file_id, @name, @media_type, 'queued', c.created_by, @now, @now, c.owner_user_id, c.scope = 'instance', c.id,
       @external_id, @version, @document_sha256
FROM knowledge.connectors c
WHERE c.workspace_id = @workspace_id AND c.id = @connector_id AND c.deleted_at IS NULL
ON CONFLICT (workspace_id, connector_id, external_id) WHERE deleted_at IS NULL AND connector_id IS NOT NULL DO NOTHING;
