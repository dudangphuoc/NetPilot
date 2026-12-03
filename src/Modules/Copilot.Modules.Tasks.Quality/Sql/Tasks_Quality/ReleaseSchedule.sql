-- copilot:query ReleaseSchedule :exec
-- Only the worker holding @lease frees the row; @last_error null marks a successful run.
UPDATE tasks_quality.schedules
SET locked_at = NULL, lease_id = NULL, next_run_at = @next_run_at, last_run_at = @now, last_error = @last_error
WHERE workspace_id = @workspace_id AND lease_id = @lease;
