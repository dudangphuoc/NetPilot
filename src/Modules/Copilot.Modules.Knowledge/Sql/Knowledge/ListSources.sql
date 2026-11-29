-- copilot:query ListSources :many
-- One page of sources, newest first (keyset on created_at, id). Scope: workspace (shared), private (every user's own,
-- or only @owner's), threads (chat attachments), instance (instance-wide, C-48); @query filters by name.
SELECT id, thread_id, file_id, name, media_type, status, stage, error, chunks, entities, relations, created_by, created_at, updated_at, owner_user_id, instance_wide
FROM knowledge.sources
WHERE workspace_id = @workspace_id AND deleted_at IS NULL
  AND CASE @scope::text
        WHEN 'workspace' THEN owner_user_id IS NULL AND thread_id IS NULL AND NOT instance_wide
        WHEN 'instance' THEN instance_wide
        WHEN 'private' THEN owner_user_id IS NOT NULL AND thread_id IS NULL AND (@owner::uuid IS NULL OR owner_user_id = @owner)
        WHEN 'threads' THEN thread_id IS NOT NULL
        ELSE true END
  AND (@query::text = '' OR name ILIKE '%' || @query || '%')
  AND (@before_at::timestamptz IS NULL OR (created_at, id) < (@before_at, @before_id::uuid))
ORDER BY created_at DESC, id DESC
LIMIT @limit;
