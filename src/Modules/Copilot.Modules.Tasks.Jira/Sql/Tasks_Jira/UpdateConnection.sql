-- copilot:query UpdateConnection :scalar
-- A null @secret (@webhook_secret) keeps the stored token (webhook secret). A new site or JQL clears the cursor so the next run reads everything again.
UPDATE tasks_jira.connections
SET name = @name, base_url = @base_url, auth_email = @auth_email, secret = coalesce(@secret, secret), key_version = coalesce(@key_version, key_version),
    webhook_secret = coalesce(@webhook_secret, webhook_secret), webhook_key_version = coalesce(@webhook_key_version, webhook_key_version),
    cursor = CASE WHEN jql = @jql AND base_url = @base_url THEN cursor ELSE NULL END,
    jql = @jql, story_point_field = @story_point_field, issue_type = @issue_type, cron = @cron, timezone = @timezone, enabled = @enabled,
    next_run_at = @next_run_at, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id
RETURNING 1;
