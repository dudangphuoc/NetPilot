-- copilot:query InsertProjectConnection :exec
-- The legacy credential columns are NOT NULL: they get the site and e-mail of the global connection and an empty secret, never read.
INSERT INTO tasks_jira.connections (id, workspace_id, name, base_url, auth_email, secret, key_version, jql, story_point_field, issue_type, cron,
    timezone, enabled, next_run_at, global_connection_id, created_by, created_at, updated_at, sync_scope)
SELECT @id, @workspace_id, @name, g.base_url, g.auth_email, '\x'::bytea, 0, @jql, @story_point_field, @issue_type, @cron, @timezone, @enabled,
    @next_run_at, g.id, @created_by, @now, @now, @sync_scope
FROM tasks_jira.global_connections g WHERE g.id = @global_connection_id;
