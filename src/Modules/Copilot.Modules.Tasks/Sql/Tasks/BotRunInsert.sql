-- copilot:query BotRunInsert :exec
INSERT INTO tasks.bot_runs (id, workspace_id, project_id, job_id, kind, trigger, status, started_by, created_at)
VALUES (@id, @workspace_id, @project_id, @job_id, @kind, @trigger, 'pending', @started_by, @now);
