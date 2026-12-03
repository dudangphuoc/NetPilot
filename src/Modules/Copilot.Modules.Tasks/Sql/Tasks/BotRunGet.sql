-- copilot:query BotRunGet :one
SELECT id, project_id, job_id, kind, trigger, status, run_id, message_id, error, started_by, created_at
FROM tasks.bot_runs WHERE workspace_id = @workspace_id AND id = @id;
