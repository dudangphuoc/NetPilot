-- copilot:query GetWebhookConnection :one
-- copilot:no-workspace an anonymous webhook names only the connection; the workspace comes from the row after the signature is checked.
SELECT id, workspace_id, webhook_secret, webhook_key_version FROM tasks_jira.connections WHERE id = @id;
