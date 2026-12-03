-- copilot:query LockUserToken :one
SELECT login, tokens, key_version, updated_at FROM tasks_github.user_tokens WHERE user_id = @user_id FOR UPDATE;
