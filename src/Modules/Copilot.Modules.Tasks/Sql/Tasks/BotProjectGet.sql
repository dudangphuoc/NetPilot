-- copilot:query BotProjectGet :one
-- The project as the bot sees it (D27, D28): its bot user, BOT thread and provider choice.
SELECT id, workspace_id, name, created_by, closed_at, bot_user_id, bot_thread_id, bot_connection_id, bot_model
FROM tasks.projects WHERE workspace_id = @workspace_id AND id = @id;
