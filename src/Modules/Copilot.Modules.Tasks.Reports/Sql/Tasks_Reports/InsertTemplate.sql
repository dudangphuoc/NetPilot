-- copilot:query InsertTemplate :exec
INSERT INTO tasks_reports.templates (id, workspace_id, name, source_file_id, css, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @name, @source_file_id, @css, @created_by, @now, @now);
