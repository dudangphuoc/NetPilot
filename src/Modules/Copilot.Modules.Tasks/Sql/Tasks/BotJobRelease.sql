-- copilot:query BotJobRelease :exec
-- Only the holder of the lease moves the schedule; a job saved meanwhile keeps its new next_run_at.
UPDATE tasks.bot_jobs SET locked_at = NULL, lease_id = NULL, next_run_at = @next_run_at
WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease;
