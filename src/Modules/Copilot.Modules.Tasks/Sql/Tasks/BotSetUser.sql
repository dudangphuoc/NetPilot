-- copilot:query BotSetUser :exec
UPDATE tasks.projects SET bot_user_id = @bot_user_id WHERE workspace_id = @workspace_id AND id = @id AND bot_user_id IS NULL;
