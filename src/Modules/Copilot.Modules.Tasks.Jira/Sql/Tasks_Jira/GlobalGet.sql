-- copilot:query GlobalGet :one
-- copilot:no-workspace server side only (test, save): carries the sealed token and webhook secret.
SELECT id, name, base_url, auth_email, secret, webhook_secret, key_version, webhook, poll_minutes FROM tasks_jira.global_connections WHERE id = @id;
