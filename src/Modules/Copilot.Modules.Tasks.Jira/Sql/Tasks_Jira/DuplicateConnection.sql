-- copilot:query DuplicateConnection :exec
-- Project duplicate (plan 13 D42): the copy points at the same global connection with the same JQL and mapping, switched off so two
-- projects never pull the same issues until an admin turns the copy on. Legacy credential columns get the global site and an empty secret.
INSERT INTO tasks_jira.connections (id, workspace_id, name, base_url, auth_email, secret, key_version, jql, story_point_field, issue_type, cron,
    timezone, enabled, next_run_at, global_connection_id, created_by, created_at, updated_at)
SELECT @id, @target_workspace_id, c.name, g.base_url, g.auth_email, '\x'::bytea, 0, c.jql, c.story_point_field, c.issue_type, c.cron, c.timezone,
    false, NULL, g.id, @created_by, @now, @now
FROM tasks_jira.connections c
JOIN tasks_jira.global_connections g ON g.id = c.global_connection_id
WHERE c.workspace_id = @source_workspace_id
ORDER BY c.created_at, c.id
LIMIT 1;
