-- copilot:query ProjectJoinRequestGet :one
-- copilot:no-workspace one request; callers check the admin role of its project or that it is their own.
SELECT r.id, r.project_id, p.name AS project_name, p.key AS project_key, r.user_id, r.role, r.message, r.created_at, r.expires_at, r.decided_at,
       r.decided_by, COALESCE(r.decision, CASE WHEN r.expires_at <= @now THEN 'expired' ELSE 'pending' END) AS state
FROM tasks.project_join_requests r
JOIN tasks.projects p ON p.id = r.project_id
WHERE r.id = @id;
