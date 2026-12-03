-- copilot:query FinishImportRun :exec
-- Leaves the connection (cursor, schedule, lease) untouched: an import with its own JQL must not move the poll cursor.
-- Not conditioned on status = 'running', because StartRun of the scheduled worker may have closed it as interrupted meanwhile.
UPDATE tasks_jira.sync_runs
SET status = @status, created = @created, updated = @updated, unchanged = @unchanged, failed = @failed, error = @error, finished_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
