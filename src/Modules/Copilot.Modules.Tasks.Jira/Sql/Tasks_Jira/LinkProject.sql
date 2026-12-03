-- copilot:query LinkProject :exec
-- A Copilot project fed by a Jira project; tasks created in it get a Jira issue (Q4c). The first connection to claim it keeps it.
INSERT INTO tasks_jira.project_links (workspace_id, connection_id, project_id, jira_project_key, created_at)
VALUES (@workspace_id, @connection_id, @project_id, @jira_project_key, @now)
ON CONFLICT (workspace_id, project_id) DO NOTHING;
