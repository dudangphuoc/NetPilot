-- copilot:query FindSessionPrincipal :one
SELECT s.id AS session_id, s.user_id, u.is_instance_admin, s.last_seen_at
FROM iam.sessions s JOIN iam.users u ON u.id = s.user_id
WHERE s.token_hash = @token_hash AND s.revoked_at IS NULL AND s.expires_at > @now AND s.last_seen_at > @idle_since AND u.disabled_at IS NULL;
