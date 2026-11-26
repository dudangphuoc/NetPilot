-- copilot:query ListUserSessions :many
SELECT id, user_agent, created_at, last_seen_at, expires_at FROM iam.sessions
WHERE user_id = @user_id AND revoked_at IS NULL AND expires_at > @now ORDER BY last_seen_at DESC;
