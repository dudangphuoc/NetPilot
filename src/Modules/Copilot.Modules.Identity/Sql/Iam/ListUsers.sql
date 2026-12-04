-- copilot:query ListUsers :many
-- copilot:no-workspace instance admins only: every user with how they joined and when they were last seen
SELECT u.id, u.email, u.name, u.is_instance_admin, u.admin_dashboard, u.created_at, u.disabled_at, u.status, u.integrations_admin,
       (SELECT max(s.last_seen_at) FROM iam.sessions s WHERE s.user_id = u.id) AS last_seen_at,
       (SELECT count(*)::int FROM iam.members m WHERE m.user_id = u.id) AS workspaces
FROM iam.users u
ORDER BY u.created_at DESC;
