-- copilot:query ProjectAiSet :exec
UPDATE tasks.projects SET bot_connection_id = @bot_connection_id, bot_model = @bot_model, updated_at = @now WHERE workspace_id = @workspace_id AND id = @id;
