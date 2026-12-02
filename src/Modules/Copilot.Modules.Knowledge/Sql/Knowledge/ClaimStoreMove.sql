-- copilot:query ClaimStoreMove :one
-- copilot:no-workspace background mover: one migrating workspace whose lease (locked_at) is free or older than 5 minutes, SKIP LOCKED;
-- @lease identifies this claim, so a mover whose lease was taken over stops at its next step.
UPDATE knowledge.workspace_stores SET locked_at = @now, lease_id = @lease
WHERE workspace_id = (SELECT workspace_id FROM knowledge.workspace_stores
                      WHERE state = 'migrating' AND (locked_at IS NULL OR locked_at < @now - interval '5 minutes')
                      ORDER BY updated_at FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING workspace_id, store_id, target_store_id;
