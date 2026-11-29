-- copilot:query MarkEventsCompacted :exec
-- copilot:no-workspace maintenance marker written by EventCompactionWorker for a run it already selected
UPDATE runs.runs SET events_compacted_at = @at WHERE id = @run_id;
