-- copilot:query InsertUserLogin :exec
INSERT INTO tasks_github.user_logins (id, user_id, device_code, key_version, interval_seconds, next_poll_at, expires_at, created_at)
VALUES (@id, @user_id, @device_code, @key_version, @interval_seconds, @next_poll_at, @expires_at, @now);
