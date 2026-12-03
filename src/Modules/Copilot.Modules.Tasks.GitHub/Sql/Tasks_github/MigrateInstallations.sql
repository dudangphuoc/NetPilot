-- copilot:query MigrateInstallations :exec
-- copilot:no-workspace start-up migrator.
UPDATE tasks_github.installations SET global_connection_id = @global_connection_id WHERE workspace_id = @workspace_id AND global_connection_id IS NULL;
