-- FIX-12: finished runs get their consecutive TextDelta / ReasoningDelta rows merged once (EventCompactionWorker).
ALTER TABLE runs.runs ADD COLUMN events_compacted_at timestamptz;
CREATE INDEX runs_events_uncompacted ON runs.runs (updated_at)
    WHERE events_compacted_at IS NULL AND status IN ('completed', 'failed', 'cancelled');
