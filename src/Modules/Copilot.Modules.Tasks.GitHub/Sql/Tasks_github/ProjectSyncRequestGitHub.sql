-- copilot:query ProjectSyncRequestGitHub :one
-- "Sync now" (plan 13 D56): every repo of the project workspace whose lease is free becomes due now; a repo a worker holds stays as it is and
-- is reported as running.
WITH due AS (
    UPDATE tasks_github.repos SET next_sync_at = @now
    WHERE workspace_id = @workspace_id AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
    RETURNING 1)
SELECT (SELECT count(*)::int FROM due) AS scheduled,
       (SELECT count(*)::int FROM tasks_github.repos
        WHERE workspace_id = @workspace_id AND locked_at IS NOT NULL AND locked_at >= @now - interval '10 minutes') AS locked;
