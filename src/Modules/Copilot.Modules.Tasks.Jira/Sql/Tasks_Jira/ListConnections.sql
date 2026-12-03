-- copilot:query ListConnections :many
-- No secret column: the token never leaves the server.
SELECT id, name, base_url, auth_email, jql, story_point_field, issue_type, cron, timezone, enabled, cursor, next_run_at, run_requested_at,
       last_run_id, created_at, updated_at, webhook_secret IS NOT NULL AS has_webhook_secret
FROM tasks_jira.connections WHERE workspace_id = @workspace_id ORDER BY name;
