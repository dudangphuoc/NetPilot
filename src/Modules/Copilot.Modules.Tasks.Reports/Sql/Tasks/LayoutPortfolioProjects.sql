-- copilot:query LayoutPortfolioProjects :many
-- copilot:no-workspace projects are shared by membership (plan 13 D28), not by workspace
WITH mine AS (SELECT m.project_id FROM tasks.project_members m WHERE m.user_id = @user_id)
SELECT p.id, p.key, p.name
FROM mine
JOIN tasks.projects p ON p.id = mine.project_id
WHERE p.closed_at IS NULL
ORDER BY p.created_at, p.id;
