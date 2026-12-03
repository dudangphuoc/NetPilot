-- copilot:query ProjectSetClosed :exec
UPDATE tasks.projects SET closed_at = @closed_at, updated_at = @now WHERE workspace_id = @workspace_id AND id = @id;
