-- copilot:query FindPersonByUser :scalar
SELECT id FROM tasks.people WHERE workspace_id = @workspace_id AND user_id = @user_id;
