-- copilot:query GetUserLogin :one
SELECT id, device_code, key_version, interval_seconds, next_poll_at, expires_at, workspace_id FROM tasks_github.user_logins WHERE id = @id AND user_id = @user_id;
