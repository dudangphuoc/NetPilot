-- copilot:query FailDelivery :exec
-- copilot:no-workspace background worker: the delivery is addressed by its id and lease; App deliveries have no workspace.
UPDATE tasks_github.deliveries SET locked_at = NULL, lease_id = NULL, error = @error, next_at = @next_at WHERE id = @id AND lease_id = @lease;
