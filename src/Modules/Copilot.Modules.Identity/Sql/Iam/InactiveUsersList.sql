-- copilot:query InactiveUsersList :many
-- copilot:no-workspace instance admins only: active accounts whose last session was seen before @cutoff; never signed in counts from created_at (plan 13 D21).
SELECT u.id, u.email, u.name, s.last_seen_at, u.created_at,
       floor(extract(epoch FROM (@now - coalesce(s.last_seen_at, u.created_at))) / 86400)::int AS inactive_days
FROM iam.users u
LEFT JOIN (SELECT user_id, max(last_seen_at) AS last_seen_at FROM iam.sessions GROUP BY user_id) s ON s.user_id = u.id
WHERE u.status = 'active' AND u.disabled_at IS NULL AND coalesce(s.last_seen_at, u.created_at) <= @cutoff
ORDER BY coalesce(s.last_seen_at, u.created_at), u.email
LIMIT 1000;
