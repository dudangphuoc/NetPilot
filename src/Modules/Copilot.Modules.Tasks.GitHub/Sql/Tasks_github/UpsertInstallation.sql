-- copilot:query UpsertInstallation :exec
-- The installation is remembered with the global connection the workspace is bound to (plan 13 D12).
INSERT INTO tasks_github.installations (workspace_id, installation_id, account_login, created_by, created_at, global_connection_id)
VALUES (@workspace_id, @installation_id, @account_login, @created_by, @now,
        (SELECT global_connection_id FROM tasks_github.project_bindings WHERE workspace_id = @workspace_id))
ON CONFLICT (workspace_id, installation_id) DO UPDATE SET account_login = EXCLUDED.account_login, global_connection_id = EXCLUDED.global_connection_id;
