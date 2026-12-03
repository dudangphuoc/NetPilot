-- copilot:query ViewList :many
SELECT id, workspace_id, project_id, name, layout, position, config::text AS config, created_by, created_at, updated_at
FROM tasks.project_views WHERE workspace_id = @workspace_id AND project_id = @project_id
ORDER BY position, created_at, id;
