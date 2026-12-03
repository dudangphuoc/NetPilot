-- copilot:query ViewInsert :exec
INSERT INTO tasks.project_views (id, workspace_id, project_id, name, layout, position, config, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @project_id, @name, @layout,
        (SELECT coalesce(max(position) + 1, 0) FROM tasks.project_views WHERE workspace_id = @workspace_id AND project_id = @project_id),
        @config::jsonb, @created_by, @now, @now);
