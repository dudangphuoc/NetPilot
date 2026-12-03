-- copilot:query TrimRuns :exec
-- Keeps the 50 newest runs of a connection (D10).
DELETE FROM tasks_jira.sync_runs
WHERE workspace_id = @workspace_id AND connection_id = @connection_id
  AND id NOT IN (SELECT id FROM tasks_jira.sync_runs WHERE workspace_id = @workspace_id AND connection_id = @connection_id
                 ORDER BY started_at DESC, id DESC LIMIT 50);
