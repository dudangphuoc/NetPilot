-- copilot:query PublicLocate :one
-- copilot:no-workspace anonymous lookup of the public address of an internal task link; numbering matches PublicItems. No row when the project is
-- not published or the item is missing, deleted remotely or deleted.
WITH n AS (
    SELECT i.id, i.deleted_remote_at, i.deleted_at, p.public_slug,
           (row_number() OVER (ORDER BY i.created_at, i.id))::int AS number
    FROM tasks.projects p
    JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id
    WHERE p.id = @project_id AND p.published_at IS NOT NULL AND p.public_slug IS NOT NULL)
SELECT n.public_slug AS slug, n.number
FROM n
WHERE n.id = @item_id AND n.deleted_remote_at IS NULL AND n.deleted_at IS NULL;
