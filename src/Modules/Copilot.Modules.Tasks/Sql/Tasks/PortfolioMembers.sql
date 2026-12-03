-- copilot:query PortfolioMembers :many
-- copilot:no-workspace members of @project_ids where @user_id is admin or owner (plan 13 D29); other projects return nothing.
SELECT pm.user_id, pm.project_id, p.key AS project_key, p.name AS project_name, pm.role, pm.added_at
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
JOIN tasks.project_members pm ON pm.project_id = m.project_id
WHERE m.user_id = @user_id AND m.role IN ('owner', 'admin') AND m.project_id = ANY(@project_ids)
ORDER BY p.key, pm.user_id
LIMIT 20000;
