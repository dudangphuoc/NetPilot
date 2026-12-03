-- copilot:query LayoutPortfolioFields :many
WITH mine AS (SELECT m.project_id FROM tasks.project_members m WHERE m.user_id = @user_id)
SELECT (array_agg(f.id ORDER BY f.id))[1] AS id, min(f.name) AS name, min(f.kind) AS kind
FROM mine
JOIN tasks.projects p ON p.id = mine.project_id AND p.closed_at IS NULL
JOIN tasks.project_fields f ON f.workspace_id = p.workspace_id AND f.project_id = p.id
GROUP BY lower(f.name)
ORDER BY lower(f.name);
