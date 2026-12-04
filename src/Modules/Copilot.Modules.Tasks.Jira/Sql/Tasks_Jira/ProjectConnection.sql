-- copilot:query ProjectConnection :one
-- The connection of a project workspace (the oldest one when an old workspace still has several).
SELECT c.id, c.global_connection_id, coalesce(l.jira_project_key, '') AS jira_project_key, c.sync_scope
FROM tasks_jira.connections c
LEFT JOIN tasks_jira.project_links l ON l.workspace_id = c.workspace_id AND l.connection_id = c.id AND l.project_id = @project_id
WHERE c.workspace_id = @workspace_id ORDER BY c.created_at, c.id LIMIT 1;
