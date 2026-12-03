-- copilot:query UpsertUserToken :exec
INSERT INTO tasks_github.workspace_user_tokens (workspace_id, user_id, login, tokens, key_version, updated_at)
VALUES (@workspace_id, @user_id, @login, @tokens, @key_version, @now)
ON CONFLICT (workspace_id, user_id) DO UPDATE SET login = EXCLUDED.login, tokens = EXCLUDED.tokens, key_version = EXCLUDED.key_version,
    updated_at = EXCLUDED.updated_at;
