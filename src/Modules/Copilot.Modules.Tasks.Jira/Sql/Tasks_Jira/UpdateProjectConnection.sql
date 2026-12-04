-- copilot:query UpdateProjectConnection :scalar
-- Another global connection or JQL clears the cursor so the next run reads everything again.
UPDATE tasks_jira.connections
SET cursor = CASE WHEN jql = @jql AND global_connection_id = @global_connection_id THEN cursor ELSE NULL END,
    global_connection_id = @global_connection_id, jql = @jql, story_point_field = @story_point_field, issue_type = @issue_type, cron = @cron,
    timezone = @timezone, enabled = @enabled, next_run_at = @next_run_at, sync_scope = @sync_scope, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id
RETURNING 1;
