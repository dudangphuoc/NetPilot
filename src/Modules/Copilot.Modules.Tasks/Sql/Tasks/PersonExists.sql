-- copilot:query PersonExists :scalar
SELECT EXISTS (SELECT 1 FROM tasks.people WHERE workspace_id = @workspace_id AND id = @id);
