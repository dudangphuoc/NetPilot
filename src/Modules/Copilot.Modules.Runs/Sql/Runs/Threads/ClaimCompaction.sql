-- copilot:query ClaimCompaction :one
-- copilot:no-workspace background worker: oldest pending compaction of any thread (or one stuck > 10 min), SKIP LOCKED
UPDATE runs.compactions SET status = 'running', locked_at = @now
WHERE id = (SELECT id FROM runs.compactions
            WHERE status = 'pending' OR (status = 'running' AND locked_at < @now - interval '10 minutes')
            ORDER BY created_at FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, thread_id, upto_message_id, workspace_id, requested_by, instructions;
