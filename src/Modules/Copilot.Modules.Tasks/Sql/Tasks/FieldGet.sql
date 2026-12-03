-- copilot:query FieldGet :one
SELECT id, workspace_id, project_id, name, kind, position, settings::text AS settings, created_at, updated_at
FROM tasks.project_fields WHERE workspace_id = @workspace_id AND id = @id;
