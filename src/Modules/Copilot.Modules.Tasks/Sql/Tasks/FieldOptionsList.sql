-- copilot:query FieldOptionsList :many
SELECT o.id, o.field_id, o.name, o.color, o.category, o.position
FROM tasks.field_options o JOIN tasks.project_fields f ON f.workspace_id = o.workspace_id AND f.id = o.field_id
WHERE o.workspace_id = @workspace_id AND f.project_id = @project_id
ORDER BY o.position, o.name;
