-- copilot:query ViewDelete :exec
DELETE FROM tasks.project_views WHERE workspace_id = @workspace_id AND id = @id;
