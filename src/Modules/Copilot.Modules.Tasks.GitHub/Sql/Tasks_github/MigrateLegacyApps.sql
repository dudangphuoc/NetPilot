-- copilot:query MigrateLegacyApps :many
-- copilot:no-workspace start-up migrator (plan 13 D16): Apps of workspaces that are not bound to a global connection yet.
SELECT a.workspace_id, a.app_id, a.client_id, a.private_key, a.webhook_secret, a.client_secret, a.key_version, a.updated_by
FROM tasks_github.workspace_apps a
WHERE NOT EXISTS (SELECT 1 FROM tasks_github.project_bindings b WHERE b.workspace_id = a.workspace_id)
ORDER BY a.updated_at, a.workspace_id;
