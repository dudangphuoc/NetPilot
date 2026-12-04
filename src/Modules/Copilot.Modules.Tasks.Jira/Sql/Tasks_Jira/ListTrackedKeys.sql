-- copilot:query ListTrackedKeys :many
-- Jira keys a 'selected' connection keeps in sync: the issues already linked to a task (pulled by key or created before).
SELECT jira_key FROM tasks_jira.links WHERE workspace_id = @workspace_id AND connection_id = @connection_id ORDER BY jira_key;
