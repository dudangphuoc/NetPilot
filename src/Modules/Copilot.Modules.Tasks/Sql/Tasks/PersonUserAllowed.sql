-- copilot:query PersonUserAllowed :scalar
-- True when the person already holds @user_id (a later edit of a person whose user left the workspace keeps the link).
SELECT EXISTS (SELECT 1 FROM tasks.people WHERE workspace_id = @workspace_id AND id = @id AND user_id = @user_id);
