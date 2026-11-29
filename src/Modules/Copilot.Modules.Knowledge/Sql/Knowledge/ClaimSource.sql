-- copilot:query ClaimSource :one
-- copilot:no-workspace background worker: oldest queued source of any workspace (or one stuck > 30 min), SKIP LOCKED
UPDATE knowledge.sources SET status = 'processing', stage = 'start', locked_at = @now, updated_at = @now
WHERE id = (SELECT id FROM knowledge.sources WHERE deleted_at IS NULL
              AND (status = 'queued' OR (status = 'processing' AND locked_at < @now - interval '30 minutes'))
            ORDER BY created_at FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, thread_id, file_id, name, media_type, created_by;
