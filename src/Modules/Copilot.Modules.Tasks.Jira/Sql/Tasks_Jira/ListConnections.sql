-- copilot:query ListConnections :many
-- No secret and no service account e-mail: project members only see which global connection the project uses.
SELECT c.id, c.name, g.base_url, c.jql, c.story_point_field, c.issue_type, c.cron, c.timezone, c.enabled, c.cursor, c.next_run_at,
       c.run_requested_at, c.last_run_id, c.created_at, c.updated_at, c.global_connection_id, g.name AS global_name
FROM tasks_jira.connections c JOIN tasks_jira.global_connections g ON g.id = c.global_connection_id
WHERE c.workspace_id = @workspace_id ORDER BY c.name;
