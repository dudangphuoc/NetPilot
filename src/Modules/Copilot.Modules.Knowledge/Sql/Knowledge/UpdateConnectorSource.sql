-- copilot:query UpdateConnectorSource :scalar
-- New content of a synced document: requeued with the new file unless it is being processed (the worker would mark the
-- old content ready). Returns the previous file id; NULL = not updated.
UPDATE knowledge.sources s
SET file_id = @file_id, name = @name, media_type = @media_type, version = @version, document_sha256 = @document_sha256, status = 'queued',
    stage = '', error = '', chunks = 0, entities = 0, relations = 0, locked_at = NULL, updated_at = @now
FROM (SELECT id, file_id FROM knowledge.sources WHERE workspace_id = @workspace_id AND id = @id FOR UPDATE) old
WHERE s.id = old.id AND s.workspace_id = @workspace_id AND s.connector_id = @connector_id AND s.deleted_at IS NULL AND s.status <> 'processing'
RETURNING old.file_id;
