-- copilot:query ClaimConnectorPurge :one
-- copilot:no-workspace background worker: one deleted connector whose sources still have to be deleted, not held by a run (C-55 D14)
UPDATE knowledge.connectors SET locked_at = @now, lease_id = @lease
WHERE id = (SELECT id FROM knowledge.connectors
            WHERE purge AND purged_at IS NULL AND deleted_at IS NOT NULL AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
            ORDER BY deleted_at, id FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, run_requested_at, target, context_pack_id;
