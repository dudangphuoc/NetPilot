-- copilot:query FinishSource :exec
-- copilot:no-workspace background worker result on a claimed source
UPDATE knowledge.sources SET status = @status, stage = '', error = @error, locked_at = NULL, updated_at = @now WHERE id = @id;
