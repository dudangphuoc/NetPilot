-- copilot:query BotJobSetLastRun :exec
UPDATE tasks.bot_jobs SET last_run_id = @last_run_id WHERE workspace_id = @workspace_id AND id = @id;
