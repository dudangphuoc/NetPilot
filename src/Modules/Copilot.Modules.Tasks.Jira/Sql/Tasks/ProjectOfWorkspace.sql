-- copilot:query ProjectOfWorkspace :one
-- The project a hidden workspace belongs to (D22); Jira imports land in it. None for a standard workspace.
SELECT id FROM tasks.projects WHERE workspace_id = @workspace_id;
