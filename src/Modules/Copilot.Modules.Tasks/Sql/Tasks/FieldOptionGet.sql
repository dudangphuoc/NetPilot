-- copilot:query FieldOptionGet :one
SELECT id, field_id, name, color, category, position FROM tasks.field_options WHERE workspace_id = @workspace_id AND id = @id;
