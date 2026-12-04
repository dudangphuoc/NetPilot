-- copilot:query JiraProjectCreator :scalar
-- Fallback owner of files downloaded from Jira when the connection has no creator.
SELECT created_by FROM tasks.projects WHERE workspace_id = @workspace_id LIMIT 1;
