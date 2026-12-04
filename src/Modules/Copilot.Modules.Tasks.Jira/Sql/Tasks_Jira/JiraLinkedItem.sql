-- copilot:query JiraLinkedItem :scalar
-- The task that mirrors Jira issue @jira_id on this connection.
SELECT item_id FROM tasks_jira.links WHERE workspace_id = @workspace_id AND connection_id = @connection_id AND jira_id = @jira_id;
