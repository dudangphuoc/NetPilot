-- copilot:query StartRun :exec
-- Runs left 'running' by a worker that lost its lease are closed before the new run starts (a data-modifying CTE always runs).
WITH interrupted AS (
    UPDATE tasks_jira.sync_runs SET status = 'failed', error = 'TASKS_JIRA_INTERRUPTED: the run stopped before it finished', finished_at = @now
    WHERE workspace_id = @workspace_id AND connection_id = @connection_id AND status = 'running'
    RETURNING id)
INSERT INTO tasks_jira.sync_runs (id, workspace_id, connection_id, trigger, status, started_at)
VALUES (@id, @workspace_id, @connection_id, @trigger, 'running', @now);
