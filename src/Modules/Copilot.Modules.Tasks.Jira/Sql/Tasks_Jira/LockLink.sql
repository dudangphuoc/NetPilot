-- copilot:query LockLink :one
SELECT id, connection_id, jira_id, jira_key, item_id, jira_updated, base::text AS base, synced_at, conflict::text AS conflict
FROM tasks_jira.links
WHERE workspace_id = @workspace_id AND connection_id = @connection_id AND jira_id = @jira_id
FOR UPDATE;
