-- copilot:query TouchThread :exec
-- copilot:no-workspace by id after the owner check
UPDATE runs.threads SET updated_at = @now WHERE id = @id;
