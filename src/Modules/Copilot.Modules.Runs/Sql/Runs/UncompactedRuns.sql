-- copilot:query UncompactedRuns :many
-- copilot:no-workspace maintenance over every workspace: finished runs whose streamed deltas are not merged yet
SELECT id FROM runs.runs
WHERE events_compacted_at IS NULL AND status IN ('completed', 'failed', 'cancelled') AND updated_at < @before
ORDER BY updated_at LIMIT @limit;
