-- copilot:query ListProjects :many
SELECT id, key, name, created_at, updated_at FROM tasks.projects WHERE workspace_id = @workspace_id ORDER BY key;
