-- copilot:query FieldInsert :exec
INSERT INTO tasks.project_fields (id, workspace_id, project_id, name, kind, position, settings, created_at, updated_at)
VALUES (@id, @workspace_id, @project_id, @name, @kind,
        (SELECT coalesce(max(position) + 1, 0) FROM tasks.project_fields WHERE workspace_id = @workspace_id AND project_id = @project_id),
        @settings::jsonb, @now, @now);
