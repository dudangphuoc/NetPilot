-- copilot:query GetAppSettings :one
SELECT private_key, webhook_secret, client_secret, key_version, updated_at FROM tasks_github.app_settings WHERE id = 1;
