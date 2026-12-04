-- copilot:query PortfolioMemberRoles :many
-- copilot:no-workspace current roles of @user_ids in @project_ids, limited to projects @caller_id is a member of (plan 13 D28).
SELECT pm.project_id, pm.user_id, pm.role
FROM tasks.project_members m
JOIN tasks.project_members pm ON pm.project_id = m.project_id
WHERE m.user_id = @caller_id AND m.project_id = ANY(@project_ids) AND pm.user_id = ANY(@user_ids);
