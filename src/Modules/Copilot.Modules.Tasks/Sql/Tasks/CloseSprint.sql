-- copilot:query CloseSprint :exec
-- Tasks stay in the closed sprint; affects no row when the sprint is unknown in the workspace or already closed.
UPDATE tasks.sprints SET state = 'closed', closed_at = @now, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND state <> 'closed';
