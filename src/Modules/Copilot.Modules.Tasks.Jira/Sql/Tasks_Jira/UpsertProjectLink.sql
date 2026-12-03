-- copilot:query UpsertProjectLink :exec
-- The project admin names the Jira project key that global webhooks route to this project (plan 13 D15).
INSERT INTO tasks_jira.project_links (workspace_id, connection_id, project_id, jira_project_key, created_at)
VALUES (@workspace_id, @connection_id, @project_id, @jira_project_key, @now)
ON CONFLICT (workspace_id, project_id) DO UPDATE SET connection_id = EXCLUDED.connection_id, jira_project_key = EXCLUDED.jira_project_key;
