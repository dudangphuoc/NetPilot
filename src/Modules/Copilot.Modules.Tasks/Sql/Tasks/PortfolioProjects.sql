-- copilot:query PortfolioProjects :many
-- copilot:no-workspace the overview set (plan 13 D28): every project @user_id is a member of, with the caller's role. Every overview query
-- starts here and joins tasks.project_members on the caller again.
SELECT m.project_id, p.workspace_id, p.key, p.name, m.role, p.closed_at
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
WHERE m.user_id = @user_id
ORDER BY p.created_at DESC, p.id DESC
LIMIT 1000;
