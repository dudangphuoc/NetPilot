-- copilot:query ListReleaseJiraLinks :many
-- Jira key and pulled Jira status of the tasks a release covers (read-only, D25).
SELECT l.item_id, l.jira_key, l.jira_status
FROM tasks_jira.links l
WHERE l.workspace_id = @workspace_id AND l.item_id = ANY(@ids::uuid[]);
