-- copilot:query RequestRun :scalar
UPDATE tasks_jira.connections SET run_requested_at = @now WHERE workspace_id = @workspace_id AND id = @id RETURNING 1;
