-- copilot:query HandoverMemberProjects :many
-- copilot:no-workspace every project @user_id is a member of, with that role; offboarding walks them all (plan 13 D18).
SELECT p.id, p.workspace_id, p.key, m.role
FROM tasks.projects p
JOIN tasks.project_members m ON m.project_id = p.id
WHERE m.user_id = @user_id
ORDER BY p.key;
