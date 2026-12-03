-- copilot:query InsertSyncRun :exec
INSERT INTO tasks_github.sync_runs (id, workspace_id, repo_id, status, prs, error, started_at, finished_at)
VALUES (@id, @workspace_id, @repo_id, @status, @prs, @error, @started_at, @now);
