-- copilot:query FinishRun :exec
UPDATE evals.runs SET status = @status, passed = @passed, results = @results::jsonb, finished_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
