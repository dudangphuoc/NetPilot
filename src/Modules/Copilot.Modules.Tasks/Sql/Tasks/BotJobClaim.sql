-- copilot:query BotJobClaim :one
-- copilot:no-workspace background worker: one enabled job of an open project that is due and whose lease is free or older than 10 minutes.
UPDATE tasks.bot_jobs SET locked_at = @now, lease_id = @lease
WHERE id = (SELECT j.id FROM tasks.bot_jobs j
            JOIN tasks.projects p ON p.workspace_id = j.workspace_id AND p.id = j.project_id
            WHERE j.enabled AND j.next_run_at <= @now AND p.closed_at IS NULL
              AND (j.locked_at IS NULL OR j.locked_at < @now - interval '10 minutes')
            ORDER BY j.next_run_at, j.id FOR UPDATE OF j SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, project_id, kind, cron, timezone;
