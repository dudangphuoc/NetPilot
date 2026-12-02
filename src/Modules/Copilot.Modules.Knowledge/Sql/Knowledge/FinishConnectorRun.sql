-- copilot:query FinishConnectorRun :exec
-- Only the worker holding @lease closes its run: it stores the cursor (succeeded runs only), the next due time and frees the
-- connector; a run requested after this one started stays requested. A worker whose lease was taken over changes nothing
-- (the new claim already marked its run interrupted). A connector edited after the run started keeps the cursor (reset by the
-- edit) and the next due time computed from its new schedule. Returns 1 when the run was closed.
WITH released AS (
    UPDATE knowledge.connectors
    SET last_run_id = @run_id, cursor = CASE WHEN @status = 'succeeded' AND updated_at <= @started_at THEN @cursor ELSE cursor END,
        next_run_at = CASE WHEN updated_at <= @started_at THEN @next_run_at::timestamptz ELSE next_run_at END,
        run_requested_at = CASE WHEN run_requested_at <= @started_at THEN NULL ELSE run_requested_at END, locked_at = NULL, lease_id = NULL
    WHERE workspace_id = @workspace_id AND id = @connector_id AND lease_id = @lease
    RETURNING id)
UPDATE knowledge.connector_runs
SET status = @status, cursor = @cursor, added = @added, updated = @updated, deleted = @deleted, skipped = @skipped, failed = @failed,
    error = @error, finished_at = @now
WHERE workspace_id = @workspace_id AND id = @run_id AND status = 'running' AND EXISTS (SELECT 1 FROM released);
