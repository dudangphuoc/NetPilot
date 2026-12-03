-- copilot:query UpsertInstallation :exec
INSERT INTO tasks_github.installations (workspace_id, installation_id, account_login, created_by, created_at)
VALUES (@workspace_id, @installation_id, @account_login, @created_by, @now)
ON CONFLICT (workspace_id, installation_id) DO UPDATE SET account_login = EXCLUDED.account_login;
