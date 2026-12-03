-- copilot:query ListConflicts :many
SELECT item_id, jira_key, conflict::text AS conflict, synced_at
FROM tasks_jira.links
WHERE workspace_id = @workspace_id AND conflict IS NOT NULL
ORDER BY synced_at DESC, id
LIMIT 500;
