-- copilot:query GlobalDelete :scalar
-- copilot:no-workspace only a connection no project points at can go.
DELETE FROM tasks_jira.global_connections g
WHERE g.id = @id AND NOT EXISTS (SELECT 1 FROM tasks_jira.connections c WHERE c.global_connection_id = g.id)
RETURNING 1;
