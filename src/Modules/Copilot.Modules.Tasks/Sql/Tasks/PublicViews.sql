-- copilot:query PublicViews :many
-- Views of a published project (plan 13 D26): name, layout and config only.
SELECT v.name, v.layout AS kind, v.config::text AS config
FROM tasks.projects p
JOIN tasks.project_views v ON v.workspace_id = p.workspace_id AND v.project_id = p.id
WHERE p.public_slug = @slug AND p.published_at IS NOT NULL
ORDER BY v.position, v.created_at, v.id;
