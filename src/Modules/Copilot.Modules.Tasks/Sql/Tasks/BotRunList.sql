-- copilot:query BotRunList :many
SELECT id, project_id, job_id, kind, trigger, status, run_id, message_id, error, started_by, created_at
FROM tasks.bot_runs WHERE workspace_id = @workspace_id AND project_id = @project_id ORDER BY created_at DESC, id DESC LIMIT 50;
