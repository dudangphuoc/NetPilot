-- copilot:query FieldUpdate :exec
UPDATE tasks.project_fields SET name = @name, position = @position, updated_at = @now WHERE workspace_id = @workspace_id AND id = @id;
