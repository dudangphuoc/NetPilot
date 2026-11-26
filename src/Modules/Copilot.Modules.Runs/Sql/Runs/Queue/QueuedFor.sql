-- copilot:query QueuedFor :scalar
SELECT count(*)::int FROM runs.queue WHERE run_id = @run_id AND state IN ('queued', 'taken');
