-- copilot:query LockUserToken :one
SELECT login, tokens, key_version, updated_at FROM tasks_github.workspace_user_tokens WHERE workspace_id = @workspace_id AND user_id = @user_id FOR UPDATE;
