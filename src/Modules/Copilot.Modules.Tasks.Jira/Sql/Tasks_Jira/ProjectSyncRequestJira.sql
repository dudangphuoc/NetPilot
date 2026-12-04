-- copilot:query ProjectSyncRequestJira :scalar
-- "Sync now" (plan 13 D56): asks for a run of the project's connection unless one is already asked for or a worker holds a fresh lease.
-- No row while a connection exists means a run is already queued or running.
UPDATE tasks_jira.connections SET run_requested_at = @now
WHERE workspace_id = @workspace_id AND run_requested_at IS NULL AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
RETURNING 1;
