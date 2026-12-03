-- copilot:query ListRuns :many
SELECT id, connection_id, trigger, status, created, updated, unchanged, failed, error, started_at, finished_at
FROM tasks_jira.sync_runs
WHERE workspace_id = @workspace_id AND connection_id = @connection_id
ORDER BY started_at DESC, id DESC
LIMIT @limit;
