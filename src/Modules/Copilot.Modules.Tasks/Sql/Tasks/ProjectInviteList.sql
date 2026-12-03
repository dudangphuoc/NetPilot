-- copilot:query ProjectInviteList :many
-- copilot:no-workspace invites of one project, newest first; callers check the admin role (plan 13 D11).
SELECT i.id, i.project_id, p.name AS project_name, p.key AS project_key, i.name, i.email, i.role, i.created_by, i.created_at, i.expires_at,
       i.accepted_at, i.accepted_by, i.revoked_at,
       CASE WHEN i.accepted_at IS NOT NULL THEN 'accepted' WHEN i.revoked_at IS NOT NULL THEN 'revoked' WHEN i.expires_at <= @now THEN 'expired'
            ELSE 'pending' END AS state
FROM tasks.project_invites i
JOIN tasks.projects p ON p.id = i.project_id
WHERE i.project_id = @project_id
ORDER BY i.created_at DESC, i.id DESC
LIMIT 500;
