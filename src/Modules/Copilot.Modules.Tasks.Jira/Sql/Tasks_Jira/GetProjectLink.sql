-- copilot:query GetProjectLink :one
SELECT connection_id, jira_project_key FROM tasks_jira.project_links WHERE workspace_id = @workspace_id AND project_id = @project_id;
