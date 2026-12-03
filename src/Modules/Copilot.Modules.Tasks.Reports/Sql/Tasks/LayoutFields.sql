-- copilot:query LayoutFields :many
SELECT f.id, f.name, f.kind
FROM tasks.project_fields f
WHERE f.workspace_id = @workspace_id AND f.project_id = @project_id
ORDER BY f.position, f.id;
