-- copilot:query GlobalDelete :scalar
-- copilot:no-workspace only a connection no project is bound to can go; its sign-ins go with it.
DELETE FROM tasks_github.global_connections g
WHERE g.id = @id AND NOT EXISTS (SELECT 1 FROM tasks_github.project_bindings b WHERE b.global_connection_id = g.id)
  AND NOT EXISTS (SELECT 1 FROM tasks_github.installations i WHERE i.global_connection_id = g.id)
RETURNING 1;
