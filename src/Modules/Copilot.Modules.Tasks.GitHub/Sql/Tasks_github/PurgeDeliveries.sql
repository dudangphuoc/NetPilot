-- copilot:query PurgeDeliveries :exec
-- copilot:no-workspace background worker: processed deliveries of every workspace older than a week.
DELETE FROM tasks_github.deliveries WHERE processed_at < @before;
