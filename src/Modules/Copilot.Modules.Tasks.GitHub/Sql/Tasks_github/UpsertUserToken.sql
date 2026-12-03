-- copilot:query UpsertUserToken :exec
INSERT INTO tasks_github.user_tokens (user_id, login, tokens, key_version, updated_at) VALUES (@user_id, @login, @tokens, @key_version, @now)
ON CONFLICT (user_id) DO UPDATE SET login = EXCLUDED.login, tokens = EXCLUDED.tokens, key_version = EXCLUDED.key_version, updated_at = EXCLUDED.updated_at;
