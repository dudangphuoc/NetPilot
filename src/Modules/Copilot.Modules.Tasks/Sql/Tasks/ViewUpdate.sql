-- copilot:query ViewUpdate :exec
UPDATE tasks.project_views SET name = @name, layout = @layout, position = @position, config = @config::jsonb, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
