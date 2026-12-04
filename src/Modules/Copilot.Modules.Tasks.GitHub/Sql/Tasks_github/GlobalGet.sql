-- copilot:query GlobalGet :one
-- copilot:no-workspace server side only (save, test, webhook): carries the sealed secrets.
SELECT id, name, kind, app_id, client_id, private_key, client_secret, token, token_login, webhook_secret, key_version, poll_minutes
FROM tasks_github.global_connections WHERE id = @id;
