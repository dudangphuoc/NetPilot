-- copilot:query BotProjectGet :one
-- The project as the bot sees it (D27, D28): its bot user, BOT thread and provider choice; without its own choice the global default applies.
SELECT p.id, p.workspace_id, p.name, p.created_by, p.closed_at, p.bot_user_id, p.bot_thread_id,
       CASE WHEN p.bot_connection_id IS NULL THEN d.connection_id ELSE p.bot_connection_id END AS bot_connection_id,
       CASE WHEN p.bot_connection_id IS NULL THEN d.model ELSE p.bot_model END AS bot_model
FROM tasks.projects p LEFT JOIN tasks.ai_default d ON d.id = 1
WHERE p.workspace_id = @workspace_id AND p.id = @id;
