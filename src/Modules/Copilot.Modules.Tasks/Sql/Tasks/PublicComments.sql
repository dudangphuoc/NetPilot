-- copilot:query PublicComments :many
-- Comments of one public item, only when the project shows comments (plan 13 D26): author name, body, time.
WITH n AS (
    SELECT i.id, i.workspace_id, i.deleted_at, (row_number() OVER (ORDER BY i.created_at, i.id))::int AS number
    FROM tasks.projects p
    JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id
    WHERE p.public_slug = @slug AND p.published_at IS NOT NULL AND p.public_show_comments)
SELECT COALESCE(CASE WHEN strpos(pe.display_name, '@') = 0 THEN pe.display_name END, '') AS author, c.body, c.at AS created_at
FROM n
JOIN tasks.item_comments c ON c.workspace_id = n.workspace_id AND c.item_id = n.id
LEFT JOIN tasks.people pe ON pe.workspace_id = c.workspace_id AND pe.id = c.author_person_id
WHERE n.number = @number AND n.deleted_at IS NULL AND c.deleted_at IS NULL
ORDER BY c.at, c.id
LIMIT 500;
