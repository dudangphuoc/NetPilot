-- copilot:query StartImportRun :exec
-- A run started from /projects/ (ImportJiraIssues). Unlike StartRun it closes nothing: the scheduled worker may be running the
-- same connection at the same time, and the link row lock keeps both from writing one issue twice.
INSERT INTO tasks_jira.sync_runs (id, workspace_id, connection_id, trigger, status, started_at)
VALUES (@id, @workspace_id, @connection_id, 'manual', 'running', @now);
