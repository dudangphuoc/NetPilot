-- copilot:query ItemKeyTaken :scalar
-- True when another item of the workspace already carries @key (imports and renames check before writing).
SELECT EXISTS (SELECT 1 FROM tasks.items WHERE workspace_id = @workspace_id AND key = @key AND id <> @id);
