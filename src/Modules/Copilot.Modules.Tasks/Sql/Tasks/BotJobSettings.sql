-- copilot:query BotJobSettings :scalar
SELECT settings::text FROM tasks.bot_jobs WHERE workspace_id = @workspace_id AND project_id = @project_id AND kind = @kind;
