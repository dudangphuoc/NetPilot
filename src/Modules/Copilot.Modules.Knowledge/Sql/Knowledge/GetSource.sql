-- copilot:query GetSource :one
SELECT s.id, s.thread_id, s.file_id, s.name, s.media_type, s.status, s.stage, s.error, s.chunks, s.entities, s.relations, s.created_by, s.created_at,
       s.updated_at, s.owner_user_id, s.instance_wide, s.connector_id, s.external_id, s.version, coalesce(c.name, '') AS connector_name
FROM knowledge.sources s
LEFT JOIN knowledge.connectors c ON c.id = s.connector_id AND c.workspace_id = s.workspace_id AND c.deleted_at IS NULL
WHERE s.workspace_id = @workspace_id AND s.id = @id AND s.deleted_at IS NULL;
