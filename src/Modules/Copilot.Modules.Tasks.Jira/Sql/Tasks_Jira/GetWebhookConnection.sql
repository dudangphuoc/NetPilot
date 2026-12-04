-- copilot:query GetWebhookConnection :one
-- copilot:no-workspace deprecated route /hooks/jira/<connection id>: the workspace comes from the row after the signature of the global
-- connection it points at is checked.
SELECT c.id, c.workspace_id, c.global_connection_id, g.webhook_secret, g.key_version AS webhook_key_version
FROM tasks_jira.connections c JOIN tasks_jira.global_connections g ON g.id = c.global_connection_id WHERE c.id = @id;
