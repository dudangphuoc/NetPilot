-- copilot:query InsertEvent :exec
-- Stores the event and tells every node (LISTEN copilot_run_event, FIX-13) that the run has news.
WITH ins AS (
    INSERT INTO runs.events (run_id, seq, at, type, payload) VALUES (@run_id, @seq, @at, @type, @payload::jsonb)
    ON CONFLICT DO NOTHING RETURNING run_id
)
SELECT pg_notify('copilot_run_event', run_id) FROM ins;
