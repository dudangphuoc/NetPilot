-- copilot:query ConnectionNameTaken :scalar
SELECT EXISTS (SELECT 1 FROM tasks_jira.connections WHERE workspace_id = @workspace_id AND name = @name AND id <> @id);
