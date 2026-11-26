-- copilot:query FinishCompaction :exec
-- copilot:no-workspace background worker: the claimed row by id
UPDATE runs.compactions SET status = @status, summary = @summary, messages = @messages, tokens_before = @tokens_before,
    tokens_after = @tokens_after, model = @model, error = @error, done_at = @now
WHERE id = @id;
