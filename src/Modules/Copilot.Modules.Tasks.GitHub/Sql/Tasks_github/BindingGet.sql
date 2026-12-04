-- copilot:query BindingGet :one
SELECT g.id, g.name, g.kind, b.updated_at
FROM tasks_github.project_bindings b JOIN tasks_github.global_connections g ON g.id = b.global_connection_id
WHERE b.workspace_id = @workspace_id;
