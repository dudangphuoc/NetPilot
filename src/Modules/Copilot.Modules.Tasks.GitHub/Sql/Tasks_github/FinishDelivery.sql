-- copilot:query FinishDelivery :exec
-- copilot:no-workspace background worker: the delivery is addressed by its id and lease; App deliveries have no workspace.
UPDATE tasks_github.deliveries SET processed_at = @now, locked_at = NULL, lease_id = NULL, error = @error WHERE id = @id AND lease_id = @lease;
