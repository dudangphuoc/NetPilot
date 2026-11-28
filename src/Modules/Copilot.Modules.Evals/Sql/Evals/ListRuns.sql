-- copilot:query ListRuns :many
SELECT id, status, total, passed, results::text AS results, started_at, finished_at, model, suite, repeats FROM evals.runs
WHERE workspace_id = @workspace_id ORDER BY started_at DESC LIMIT @limit;
