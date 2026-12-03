-- copilot:query HoldLease :exec
-- 0 rows: the lease was taken over; the run stops.
UPDATE tasks_jira.connections SET locked_at = @now WHERE workspace_id = @workspace_id AND id = @id AND lease_id = @lease;
