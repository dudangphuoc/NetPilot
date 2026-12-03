-- copilot:query FieldNameTaken :scalar
SELECT EXISTS (SELECT 1 FROM tasks.project_fields
               WHERE workspace_id = @workspace_id AND project_id = @project_id AND lower(name) = lower(@name) AND id <> @id);
