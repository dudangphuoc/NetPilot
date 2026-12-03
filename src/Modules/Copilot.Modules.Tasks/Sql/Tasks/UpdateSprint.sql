-- copilot:query UpdateSprint :exec
-- Affects no row when the sprint is unknown in the workspace or already closed.
UPDATE tasks.sprints SET name = @name, starts_on = @starts_on, ends_on = @ends_on, state = @state, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND state <> 'closed';
