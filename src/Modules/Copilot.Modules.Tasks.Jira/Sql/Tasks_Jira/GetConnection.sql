-- copilot:query GetConnection :one
-- Server side only (runner, test, push): carries the sealed token of the global connection (owner GlobalIntegrations.OwnerId), never
-- mapped to a response. The credential columns of tasks_jira.connections are no longer read (plan 13 D13).
SELECT c.id, c.workspace_id, c.name, g.base_url, g.auth_email, g.secret, g.key_version, c.jql, c.story_point_field, c.issue_type, c.cron,
       c.timezone, c.enabled, c.cursor, c.updated_at, g.poll_minutes, c.sync_scope
FROM tasks_jira.connections c JOIN tasks_jira.global_connections g ON g.id = c.global_connection_id
WHERE c.workspace_id = @workspace_id AND c.id = @id;
