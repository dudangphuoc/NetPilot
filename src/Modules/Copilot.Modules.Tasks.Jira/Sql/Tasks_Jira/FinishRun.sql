-- copilot:query FinishRun :exec
-- Only the worker holding @lease closes its run. The cursor moves only when the connection was not edited after the run started
-- (an edit may have reset it); a null @cursor keeps the stored one. A run requested after this one started stays requested.
WITH released AS (
    UPDATE tasks_jira.connections
    SET last_run_id = @run_id,
        cursor = CASE WHEN updated_at <= @started_at THEN coalesce(@cursor::timestamptz, cursor) ELSE cursor END,
        next_run_at = CASE WHEN updated_at <= @started_at THEN @next_run_at::timestamptz ELSE next_run_at END,
        run_requested_at = CASE WHEN run_requested_at <= @started_at THEN NULL ELSE run_requested_at END, locked_at = NULL, lease_id = NULL
    WHERE workspace_id = @workspace_id AND id = @connection_id AND lease_id = @lease
    RETURNING id)
UPDATE tasks_jira.sync_runs
SET status = @status, created = @created, updated = @updated, unchanged = @unchanged, failed = @failed, error = @error, finished_at = @now
WHERE workspace_id = @workspace_id AND id = @run_id AND status = 'running' AND EXISTS (SELECT 1 FROM released);
