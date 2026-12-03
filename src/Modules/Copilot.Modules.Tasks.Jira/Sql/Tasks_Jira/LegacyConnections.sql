-- copilot:query LegacyConnections :many
-- copilot:no-workspace start-up migrator (plan 13 D16): project connections that still carry their own credentials.
SELECT id, workspace_id, name, base_url, auth_email, secret, key_version, webhook_secret, webhook_key_version, created_by
FROM tasks_jira.connections WHERE global_connection_id IS NULL ORDER BY created_at, id;
