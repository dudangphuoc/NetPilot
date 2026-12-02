-- copilot:query ClaimConnector :one
-- copilot:no-workspace background worker: one due (or requested) connector whose lease is free or older than 10 minutes, of a workspace
-- running fewer than @workspace_cap connectors; workspaces with the fewest runs go first, then the oldest due time (C-55 D11).
UPDATE knowledge.connectors SET locked_at = @now, lease_id = @lease
WHERE id = (SELECT c.id FROM knowledge.connectors c
            LEFT JOIN (SELECT workspace_id, count(*) AS running FROM knowledge.connectors
                       WHERE deleted_at IS NULL AND lease_id IS NOT NULL AND locked_at >= @now - interval '10 minutes'
                       GROUP BY workspace_id) b ON b.workspace_id = c.workspace_id
            WHERE c.deleted_at IS NULL AND c.kind <> 'push'
              AND ((c.enabled AND c.next_run_at <= @now) OR c.run_requested_at IS NOT NULL)
              AND (c.locked_at IS NULL OR c.locked_at < @now - interval '10 minutes')
              AND coalesce(b.running, 0) < @workspace_cap
            ORDER BY coalesce(b.running, 0), coalesce(c.run_requested_at, c.next_run_at), c.id
            FOR UPDATE OF c SKIP LOCKED LIMIT 1)
RETURNING id, workspace_id, run_requested_at, target, context_pack_id;
