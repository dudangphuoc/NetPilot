-- copilot:query UpsertUserToken :exec
INSERT INTO tasks_github.user_connection_tokens (global_connection_id, user_id, login, tokens, key_version, updated_at)
SELECT b.global_connection_id, @user_id, @login, @tokens, @key_version, @now FROM tasks_github.project_bindings b WHERE b.workspace_id = @workspace_id
ON CONFLICT (global_connection_id, user_id) DO UPDATE SET login = EXCLUDED.login, tokens = EXCLUDED.tokens, key_version = EXCLUDED.key_version,
    updated_at = EXCLUDED.updated_at;
