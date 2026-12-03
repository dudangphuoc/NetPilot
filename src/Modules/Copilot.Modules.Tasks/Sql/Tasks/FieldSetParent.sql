-- copilot:query FieldSetParent :exec
UPDATE tasks.items SET parent_id = @parent_id, version = version + 1, updated_at = @now WHERE workspace_id = @workspace_id AND id = @id;
