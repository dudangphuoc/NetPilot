-- copilot:query TouchTemplate :exec
UPDATE tasks_reports.templates SET updated_at = @now WHERE workspace_id = @workspace_id AND id = @id;
