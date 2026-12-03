-- copilot:query FieldParentCycle :scalar
-- true when @id is @parent_id itself or one of its ancestors.
WITH RECURSIVE up AS (
    SELECT id, parent_id, 1 AS depth FROM tasks.items WHERE workspace_id = @workspace_id AND id = @parent_id
    UNION ALL
    SELECT i.id, i.parent_id, up.depth + 1 FROM tasks.items i JOIN up ON i.id = up.parent_id
    WHERE i.workspace_id = @workspace_id AND up.depth < 100
)
SELECT EXISTS (SELECT 1 FROM up WHERE id = @id);
