-- copilot:query InsertSession :exec
INSERT INTO iam.sessions (id, user_id, token_hash, user_agent, created_at, last_seen_at, expires_at)
VALUES (@id, @user_id, @token_hash, @user_agent, @now, @now, @expires_at);
