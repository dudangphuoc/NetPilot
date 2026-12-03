-- copilot:query BotJobUpsert :exec
-- One job per (project, kind); saving clears a lease so the new schedule applies on the next poll.
INSERT INTO tasks.bot_jobs (id, workspace_id, project_id, kind, cron, timezone, enabled, settings, next_run_at, updated_by, updated_at)
VALUES (@id, @workspace_id, @project_id, @kind, @cron, @timezone, @enabled, @settings::jsonb, @next_run_at, @updated_by, @now)
ON CONFLICT (project_id, kind) DO UPDATE SET cron = EXCLUDED.cron, timezone = EXCLUDED.timezone, enabled = EXCLUDED.enabled,
    settings = EXCLUDED.settings, next_run_at = EXCLUDED.next_run_at, locked_at = NULL, lease_id = NULL,
    updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at
WHERE tasks.bot_jobs.workspace_id = EXCLUDED.workspace_id;
