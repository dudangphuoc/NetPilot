-- copilot:query GlobalHasLinks :scalar
-- copilot:no-workspace a global connection whose projects already mirror Jira issues (or run a sync) keeps its site.
SELECT EXISTS (SELECT 1 FROM tasks_jira.links l JOIN tasks_jira.connections c ON c.workspace_id = l.workspace_id AND c.id = l.connection_id
               WHERE c.global_connection_id = @id)
    OR EXISTS (SELECT 1 FROM tasks_jira.connections c
               WHERE c.global_connection_id = @id AND c.lease_id IS NOT NULL AND c.locked_at >= @now - interval '10 minutes');
