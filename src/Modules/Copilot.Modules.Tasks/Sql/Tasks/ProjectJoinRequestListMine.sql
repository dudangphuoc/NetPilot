-- copilot:query ProjectJoinRequestListMine :many
-- copilot:no-workspace the caller's own requests across projects.
SELECT r.id, r.project_id, p.name AS project_name, p.key AS project_key, r.user_id, r.role, r.message, r.created_at, r.expires_at, r.decided_at,
       r.decided_by, COALESCE(r.decision, CASE WHEN r.expires_at <= @now THEN 'expired' ELSE 'pending' END) AS state
FROM tasks.project_join_requests r
JOIN tasks.projects p ON p.id = r.project_id
WHERE r.user_id = @user_id
ORDER BY r.created_at DESC
LIMIT 100;
