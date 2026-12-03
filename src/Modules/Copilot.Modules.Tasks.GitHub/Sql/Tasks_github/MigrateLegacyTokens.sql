-- copilot:query MigrateLegacyTokens :many
-- copilot:no-workspace start-up migrator: token mode workspaces that are not bound to a global connection yet (token mode wins over an App).
SELECT s.workspace_id, s.token, s.token_login, s.webhook_secret, s.key_version, s.updated_by
FROM tasks_github.workspace_settings s
WHERE s.mode = 'token' AND NOT EXISTS (SELECT 1 FROM tasks_github.project_bindings b WHERE b.workspace_id = s.workspace_id)
ORDER BY s.updated_at, s.workspace_id;
