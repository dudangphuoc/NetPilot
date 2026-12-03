-- copilot:query GetAppSettings :one
SELECT private_key, webhook_secret, client_secret, key_version, updated_at, app_id, client_id FROM tasks_github.app_settings WHERE id = 1;
