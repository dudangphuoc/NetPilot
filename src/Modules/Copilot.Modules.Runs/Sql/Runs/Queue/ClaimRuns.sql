-- copilot:query ClaimRuns :many
-- Oldest queued jobs, at most @limit, taken by this node; concurrent claimers skip each other's rows.
UPDATE runs.queue SET state = 'taken', locked_by = @node, locked_at = @now
WHERE id IN (SELECT id FROM runs.queue WHERE state = 'queued' ORDER BY created_at FOR UPDATE SKIP LOCKED LIMIT @limit)
RETURNING id, run_id, kind, payload::text AS payload;
