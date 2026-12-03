-- copilot:query ProjectAiGet :one
-- The AI provider a project picked (D10, D27); callers check the role (D6).
SELECT id, workspace_id, bot_connection_id, bot_model FROM tasks.projects WHERE workspace_id = @workspace_id AND id = @id;
