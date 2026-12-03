-- copilot:query BotSetThread :exec
UPDATE tasks.projects SET bot_thread_id = @bot_thread_id WHERE workspace_id = @workspace_id AND id = @id;
