-- copilot:query InsertRun :exec
INSERT INTO evals.runs (id, workspace_id, started_by, status, total, started_at, model, suite, repeats)
VALUES (@id, @workspace_id, @started_by, 'running', @total, @now, @model, @suite, @repeats);
