-- copilot:query GlobalWebhookTargets :many
-- copilot:no-workspace a webhook signed with the secret of one global connection reaches only the projects that point at it and named the
-- Jira project key of the issue (plan 13 D15).
SELECT c.workspace_id, c.id
FROM tasks_jira.connections c
JOIN tasks_jira.project_links l ON l.workspace_id = c.workspace_id AND l.connection_id = c.id
WHERE c.global_connection_id = @global_connection_id AND upper(l.jira_project_key) = upper(@jira_project_key);
