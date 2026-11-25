-- copilot:query ListEvents :many
SELECT seq, at, type, payload::text AS payload FROM runs.events WHERE run_id = @run_id AND seq > @after_seq ORDER BY seq LIMIT 1000;
