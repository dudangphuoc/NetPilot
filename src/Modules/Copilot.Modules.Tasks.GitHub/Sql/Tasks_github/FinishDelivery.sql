-- copilot:query FinishDelivery :exec
UPDATE tasks_github.deliveries SET processed_at = @now, locked_at = NULL, lease_id = NULL, error = @error WHERE id = @id AND lease_id = @lease;
