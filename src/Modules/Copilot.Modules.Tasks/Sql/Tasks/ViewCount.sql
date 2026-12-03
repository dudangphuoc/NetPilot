-- copilot:query ViewCount :scalar
SELECT count(*)::int FROM tasks.project_views WHERE workspace_id = @workspace_id AND project_id = @project_id;
