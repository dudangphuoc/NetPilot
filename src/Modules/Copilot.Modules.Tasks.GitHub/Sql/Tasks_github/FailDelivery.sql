-- copilot:query FailDelivery :exec
UPDATE tasks_github.deliveries SET locked_at = NULL, lease_id = NULL, error = @error, next_at = @next_at WHERE id = @id AND lease_id = @lease;
