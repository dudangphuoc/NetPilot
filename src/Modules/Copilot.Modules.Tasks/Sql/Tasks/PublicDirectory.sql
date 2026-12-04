-- copilot:query PublicDirectory :many
-- copilot:no-workspace anonymous directory of published projects (tasks /projects/ signed out); subqueries stay inside p.workspace_id, no private data.
SELECT p.public_slug AS slug, p.key, p.name, p.short_description,
       coalesce(s.total, 0) AS total, coalesce(s.done, 0) AS done, coalesce(s.in_progress, 0) AS in_progress,
       greatest(p.updated_at, coalesce(s.last_item_at, p.updated_at)) AS updated_at
FROM tasks.projects p
LEFT JOIN LATERAL (
    SELECT count(*)::int AS total,
           count(*) FILTER (WHERE i.status_category = 'done')::int AS done,
           count(*) FILTER (WHERE i.status_category = 'in_progress')::int AS in_progress,
           max(i.updated_at) AS last_item_at
    FROM tasks.items i
    WHERE i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
) s ON true
WHERE p.published_at IS NOT NULL AND p.public_slug IS NOT NULL
ORDER BY updated_at DESC, p.key
LIMIT 500;
