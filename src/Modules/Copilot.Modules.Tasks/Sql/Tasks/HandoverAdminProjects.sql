-- copilot:query HandoverAdminProjects :many
-- copilot:no-workspace projects @user_id administers (owner or admin), or every project when @all (instance admin); role is the caller's, empty when not a member (plan 13 D20, D22).
SELECT p.id, p.workspace_id, p.key, coalesce(m.role, '') AS role
FROM tasks.projects p
LEFT JOIN tasks.project_members m ON m.project_id = p.id AND m.user_id = @user_id
WHERE @all OR m.role IN ('owner', 'admin')
ORDER BY p.key
LIMIT 5000;
