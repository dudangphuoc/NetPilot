-- copilot:query BotTouchThread :exec
UPDATE runs.threads SET updated_at = @now WHERE workspace_id = @workspace_id AND id = @id;
