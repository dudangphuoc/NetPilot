-- copilot:query ListSources :many
-- One page of sources, newest first (keyset on created_at, id). Scope: workspace (shared), private (every user's own,
-- or only @owner's), threads (chat attachments), instance (instance-wide, C-48); @query filters by name.
-- Synced documents carry their connector (C-55); connector_name stays empty for uploads and detached documents.
SELECT s.id, s.thread_id, s.file_id, s.name, s.media_type, s.status, s.stage, s.error, s.chunks, s.entities, s.relations, s.created_by, s.created_at,
       s.updated_at, s.owner_user_id, s.instance_wide, s.connector_id, s.external_id, s.version, coalesce(c.name, '') AS connector_name
FROM knowledge.sources s
LEFT JOIN knowledge.connectors c ON c.id = s.connector_id AND c.workspace_id = s.workspace_id AND c.deleted_at IS NULL
WHERE s.workspace_id = @workspace_id AND s.deleted_at IS NULL
  AND CASE @scope::text
        WHEN 'workspace' THEN s.owner_user_id IS NULL AND s.thread_id IS NULL AND NOT s.instance_wide
        WHEN 'instance' THEN s.instance_wide
        WHEN 'private' THEN s.owner_user_id IS NOT NULL AND s.thread_id IS NULL AND (@owner::uuid IS NULL OR s.owner_user_id = @owner)
        WHEN 'threads' THEN s.thread_id IS NOT NULL
        ELSE true END
  AND (@query::text = '' OR s.name ILIKE '%' || @query || '%')
  AND (@before_at::timestamptz IS NULL OR (s.created_at, s.id) < (@before_at, @before_id::uuid))
ORDER BY s.created_at DESC, s.id DESC
LIMIT @limit;
