-- copilot:query InsertEvent :exec
INSERT INTO runs.events (run_id, seq, at, type, payload) VALUES (@run_id, @seq, @at, @type, @payload::jsonb) ON CONFLICT DO NOTHING;
