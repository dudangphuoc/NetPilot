-- copilot:query LiveItemIds :many
SELECT i.id AS item_id
FROM tasks.items i
WHERE i.workspace_id = @workspace_id AND i.id = ANY(@ids::uuid[]) AND i.deleted_at IS NULL;
