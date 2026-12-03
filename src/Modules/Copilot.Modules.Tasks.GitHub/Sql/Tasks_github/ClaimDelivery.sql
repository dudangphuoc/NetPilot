-- copilot:query ClaimDelivery :one
-- copilot:no-workspace background worker: oldest due delivery not held by a live lease; after 5 failed attempts a delivery stays
-- unprocessed with its last error.
UPDATE tasks_github.deliveries SET locked_at = @now, lease_id = @lease, attempts = attempts + 1
WHERE id = (SELECT id FROM tasks_github.deliveries
            WHERE processed_at IS NULL AND attempts < 5 AND next_at <= @now AND (locked_at IS NULL OR locked_at < @now - interval '10 minutes')
            ORDER BY next_at, received_at FOR UPDATE SKIP LOCKED LIMIT 1)
RETURNING id, event, payload::text AS payload, attempts, workspace_id, global_connection_id;
