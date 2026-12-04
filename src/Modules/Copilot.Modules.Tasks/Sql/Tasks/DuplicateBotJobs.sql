-- copilot:query DuplicateBotJobs :exec
-- BOT jobs arrive switched off (D42); an admin turns them on in the copy.
INSERT INTO tasks.bot_jobs (id, workspace_id, project_id, kind, cron, timezone, enabled, settings, next_run_at, updated_by, updated_at)
SELECT md5(@target_project_id::text || j.id::text)::uuid, @target_workspace_id, @target_project_id, j.kind, j.cron, j.timezone, false, j.settings,
       NULL, @updated_by, @now
FROM tasks.bot_jobs j
WHERE j.workspace_id = @source_workspace_id AND j.project_id = @source_project_id
ON CONFLICT (project_id, kind) DO NOTHING;
