-- copilot:query ProjectJoinRequestList :many
-- copilot:no-workspace requests of one project, open first; an open request past expires_at reads as expired (plan 13 D9).
SELECT r.id, r.project_id, p.name AS project_name, p.key AS project_key, r.user_id, r.role, r.message, r.created_at, r.expires_at, r.decided_at,
       r.decided_by, COALESCE(r.decision, CASE WHEN r.expires_at <= @now THEN 'expired' ELSE 'pending' END) AS state
FROM tasks.project_join_requests r
JOIN tasks.projects p ON p.id = r.project_id
WHERE r.project_id = @project_id
ORDER BY r.decided_at IS NOT NULL, r.created_at DESC
LIMIT 500;
