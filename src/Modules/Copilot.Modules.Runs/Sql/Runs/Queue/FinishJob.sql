-- copilot:query FinishJob :exec
UPDATE runs.queue SET state = @state, done_at = @now WHERE id = @id;
