-- copilot:query GetRun :one
SELECT id, connection_id, trigger, status, created, updated, unchanged, failed, error, started_at, finished_at
FROM tasks_jira.sync_runs WHERE workspace_id = @workspace_id AND id = @id;
