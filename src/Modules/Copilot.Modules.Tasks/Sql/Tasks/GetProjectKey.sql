-- copilot:query GetProjectKey :scalar
SELECT key FROM tasks.projects WHERE workspace_id = @workspace_id AND id = @id;
