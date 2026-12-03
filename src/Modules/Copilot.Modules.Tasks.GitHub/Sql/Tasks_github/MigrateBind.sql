-- copilot:query MigrateBind :exec
-- copilot:no-workspace start-up migrator: binding, installations and sign-ins of one workspace; every statement is idempotent.
INSERT INTO tasks_github.project_bindings (workspace_id, global_connection_id, updated_by, updated_at)
VALUES (@workspace_id, @global_connection_id, NULL, @now) ON CONFLICT (workspace_id) DO NOTHING;
