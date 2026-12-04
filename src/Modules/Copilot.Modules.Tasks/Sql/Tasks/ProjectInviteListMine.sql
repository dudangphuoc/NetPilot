-- copilot:query ProjectInviteListMine :many
-- copilot:no-workspace open invites addressed to one email, across projects (plan 13 D11).
SELECT i.id, i.project_id, p.name AS project_name, p.key AS project_key, i.name, i.email, i.role, i.created_by, i.created_at, i.expires_at,
       i.accepted_at, i.accepted_by, i.revoked_at,
       CASE WHEN i.accepted_at IS NOT NULL THEN 'accepted' WHEN i.revoked_at IS NOT NULL THEN 'revoked' WHEN i.expires_at <= @now THEN 'expired'
            ELSE 'pending' END AS state
FROM tasks.project_invites i
JOIN tasks.projects p ON p.id = i.project_id
WHERE lower(i.email) = lower(@email) AND i.accepted_at IS NULL AND i.revoked_at IS NULL AND i.expires_at > @now AND p.closed_at IS NULL
ORDER BY i.created_at DESC
LIMIT 100;
