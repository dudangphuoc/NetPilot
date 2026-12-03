-- copilot:query PurgeDeliveries :exec
DELETE FROM tasks_github.deliveries WHERE processed_at < @before;
