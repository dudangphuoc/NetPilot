-- copilot:query FieldItemParent :scalar
SELECT parent_id FROM tasks.items WHERE workspace_id = @workspace_id AND id = @id;
