-- copilot:query FieldSubIssues :many
-- Direct children only: done = children with status_category 'done'.
SELECT i.id AS item_id, i.parent_id,
       (SELECT count(*)::int FROM tasks.items c WHERE c.workspace_id = i.workspace_id AND c.parent_id = i.id AND c.deleted_at IS NULL AND c.status_category = 'done') AS done,
       (SELECT count(*)::int FROM tasks.items c WHERE c.workspace_id = i.workspace_id AND c.parent_id = i.id AND c.deleted_at IS NULL) AS total
FROM tasks.items i WHERE i.workspace_id = @workspace_id AND i.id = ANY (@item_ids::uuid[]);
