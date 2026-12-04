-- copilot:query ProjectSyncStateGitHub :one
-- State of the project's repos for "Sync now" (plan 13 D56): repo count, running/queued flags and the latest run of any repo.
SELECT count(*)::int AS repos,
       coalesce(bool_or(rp.locked_at >= @now - interval '10 minutes'), false) AS locked,
       coalesce(bool_or(rp.next_sync_at <= @now AND (rp.locked_at IS NULL OR rp.locked_at < @now - interval '10 minutes')), false) AS due,
       (SELECT s.status FROM tasks_github.sync_runs s WHERE s.workspace_id = @workspace_id ORDER BY s.started_at DESC, s.id DESC LIMIT 1) AS status,
       (SELECT s.started_at FROM tasks_github.sync_runs s WHERE s.workspace_id = @workspace_id ORDER BY s.started_at DESC, s.id DESC LIMIT 1) AS started_at,
       (SELECT s.finished_at FROM tasks_github.sync_runs s WHERE s.workspace_id = @workspace_id ORDER BY s.started_at DESC, s.id DESC LIMIT 1) AS finished_at,
       coalesce((SELECT s.error FROM tasks_github.sync_runs s WHERE s.workspace_id = @workspace_id ORDER BY s.started_at DESC, s.id DESC LIMIT 1), '') AS error,
       coalesce((SELECT s.prs FROM tasks_github.sync_runs s WHERE s.workspace_id = @workspace_id ORDER BY s.started_at DESC, s.id DESC LIMIT 1), 0) AS count
FROM tasks_github.repos rp
WHERE rp.workspace_id = @workspace_id;
