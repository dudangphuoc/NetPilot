-- copilot:query PublicBreakdown :many
-- Items of a published project grouped by status.
SELECT i.status AS label,
       count(*)::int AS total,
       count(*) FILTER (WHERE i.status_category = 'todo')::int AS todo,
       count(*) FILTER (WHERE i.status_category = 'in_progress')::int AS in_progress,
       count(*) FILTER (WHERE i.status_category = 'done')::int AS done
FROM tasks.projects p
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
GROUP BY i.status
ORDER BY total DESC, i.status;
