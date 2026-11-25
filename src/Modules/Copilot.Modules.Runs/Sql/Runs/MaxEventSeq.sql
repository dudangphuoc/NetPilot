-- copilot:query MaxEventSeq :scalar
SELECT coalesce(max(seq), 0) FROM runs.events WHERE run_id = @run_id;
