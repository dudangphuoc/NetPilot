-- copilot:query GetConnection :one
-- Server side only (runner, test, push): carries the sealed token, never mapped to a response.
SELECT id, workspace_id, name, base_url, auth_email, secret, key_version, jql, story_point_field, issue_type, cron, timezone, enabled, cursor,
       updated_at
FROM tasks_jira.connections WHERE workspace_id = @workspace_id AND id = @id;
