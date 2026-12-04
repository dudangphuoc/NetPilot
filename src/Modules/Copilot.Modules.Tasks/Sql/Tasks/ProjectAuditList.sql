-- copilot:query ProjectAuditList :many
-- copilot:no-workspace membership events of one project, newest first; callers check the admin role.
SELECT id, project_id, actor_id, target_user_id, target_email, action, role, created_at
FROM tasks.project_access_audit
WHERE project_id = @project_id
ORDER BY created_at DESC, id DESC
LIMIT @limit;
