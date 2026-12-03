-- copilot:query BotJobList :many
SELECT id, project_id, kind, cron, timezone, enabled, settings::text AS settings, next_run_at, last_run_id, updated_at
FROM tasks.bot_jobs WHERE workspace_id = @workspace_id AND project_id = @project_id ORDER BY kind;
