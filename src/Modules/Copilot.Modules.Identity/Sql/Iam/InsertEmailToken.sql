-- copilot:query InsertEmailToken :exec
INSERT INTO iam.email_tokens (token_hash, user_id, purpose, created_at, expires_at)
VALUES (@token_hash, @user_id, @purpose, @now, @expires_at);
