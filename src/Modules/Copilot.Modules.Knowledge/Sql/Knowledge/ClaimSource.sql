-- copilot:query ClaimSource :one
-- copilot:no-workspace background worker: oldest queued source (or one stuck > 30 min) of a workspace running fewer than @workspace_cap sources, SKIP LOCKED
-- Workspaces with the fewest sources in progress go first, so one workspace with many uploads does not hold every worker (C-53).
UPDATE knowledge.sources SET status = 'processing', stage = 'start', locked_at = @now, updated_at = @now
WHERE id = (SELECT s.id FROM knowledge.sources s
            LEFT JOIN (SELECT workspace_id, count(*) AS running FROM knowledge.sources
                       WHERE status = 'processing' AND deleted_at IS NULL AND locked_at >= @now - interval '30 minutes'
                       GROUP BY workspace_id) b ON b.workspace_id = s.workspace_id
            WHERE s.deleted_at IS NULL
              AND (s.status = 'queued' OR (s.status = 'processing' AND s.locked_at < @now - interval '30 minutes'))
              AND coalesce(b.running, 0) < @workspace_cap
            ORDER BY coalesce(b.running, 0), s.created_at FOR UPDATE OF s SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, thread_id, file_id, name, media_type, created_by, owner_user_id, instance_wide;
