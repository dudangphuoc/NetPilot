-- copilot:query InsertConnection :exec
INSERT INTO tasks_jira.connections (id, workspace_id, name, base_url, auth_email, secret, key_version, jql, story_point_field, issue_type, cron,
    timezone, enabled, next_run_at, webhook_secret, webhook_key_version, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @name, @base_url, @auth_email, @secret, @key_version, @jql, @story_point_field, @issue_type, @cron,
    @timezone, @enabled, @next_run_at, @webhook_secret, @webhook_key_version, @created_by, @now, @now);
