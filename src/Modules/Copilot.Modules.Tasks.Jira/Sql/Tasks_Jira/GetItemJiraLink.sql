-- copilot:query GetItemJiraLink :one
SELECT l.connection_id, c.name AS connection_name, coalesce(g.base_url, '') AS base_url, l.jira_id, l.jira_key, l.jira_status, l.jira_status_category, l.jira_status_at, l.synced_at
FROM tasks_jira.links l
JOIN tasks_jira.connections c ON c.workspace_id = l.workspace_id AND c.id = l.connection_id
LEFT JOIN tasks_jira.global_connections g ON g.id = c.global_connection_id
WHERE l.workspace_id = @workspace_id AND l.item_id = @item_id;
