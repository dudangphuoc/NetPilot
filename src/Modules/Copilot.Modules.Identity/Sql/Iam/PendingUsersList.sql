-- copilot:query PendingUsersList :many
-- copilot:no-workspace instance admins only: self sign-ups waiting for approval (plan 13 D6), oldest first
SELECT u.id, u.email, u.name, u.is_instance_admin, u.admin_dashboard, u.created_at, u.disabled_at, u.status, u.integrations_admin,
       NULL::timestamptz AS last_seen_at, 0 AS workspaces
FROM iam.users u
WHERE u.status = 'pending'
ORDER BY u.created_at;
