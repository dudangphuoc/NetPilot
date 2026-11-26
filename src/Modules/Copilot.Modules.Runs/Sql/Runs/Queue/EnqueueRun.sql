-- copilot:query EnqueueRun :exec
INSERT INTO runs.queue (id, run_id, kind, payload, created_at) VALUES (@id, @run_id, @kind, @payload::jsonb, @now);
