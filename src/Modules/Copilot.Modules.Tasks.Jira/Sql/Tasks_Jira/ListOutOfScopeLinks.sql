-- copilot:query ListOutOfScopeLinks :many
-- Links of @connection_id whose Jira key is not in @keep_keys (cleanup after a whole-project import, PS-1842); the handler keeps the live tasks
-- of the project only (ListProjectItemIds).
SELECT item_id, jira_key
FROM tasks_jira.links
WHERE workspace_id = @workspace_id AND connection_id = @connection_id AND NOT (upper(jira_key) = ANY(@keep_keys))
ORDER BY jira_key
LIMIT 20000;
