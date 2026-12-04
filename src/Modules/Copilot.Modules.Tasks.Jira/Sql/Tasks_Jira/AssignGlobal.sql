-- copilot:query AssignGlobal :exec
-- copilot:no-workspace start-up migrator: idempotent, only a connection without a global connection is changed.
UPDATE tasks_jira.connections SET global_connection_id = @global_connection_id WHERE id = @id AND global_connection_id IS NULL;
