-- copilot:query BotRunUpdate :exec
UPDATE tasks.bot_runs SET status = @status, run_id = @run_id, message_id = @message_id, error = @error
WHERE workspace_id = @workspace_id AND id = @id;
