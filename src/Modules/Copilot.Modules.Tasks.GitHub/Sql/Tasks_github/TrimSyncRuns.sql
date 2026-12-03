-- copilot:query TrimSyncRuns :exec
-- Keeps the 50 newest runs of a repo (D10).
DELETE FROM tasks_github.sync_runs
WHERE workspace_id = @workspace_id AND repo_id = @repo_id
  AND id NOT IN (SELECT id FROM tasks_github.sync_runs WHERE workspace_id = @workspace_id AND repo_id = @repo_id ORDER BY started_at DESC LIMIT 50);
