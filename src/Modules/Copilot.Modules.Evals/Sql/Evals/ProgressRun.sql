-- copilot:query ProgressRun :exec
-- Results so far while the run is still going (the page shows progress).
UPDATE evals.runs SET passed = @passed, results = @results::jsonb WHERE workspace_id = @workspace_id AND id = @id AND status = 'running';
