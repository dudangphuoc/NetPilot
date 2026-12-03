-- copilot:query InsertDelivery :exec
-- GitHub redelivers with the same X-GitHub-Delivery id; a repeat is accepted and ignored.
INSERT INTO tasks_github.deliveries (id, delivery_id, event, payload, received_at, next_at)
VALUES (@id, @delivery_id, @event_name, @payload::jsonb, @now, @now)
ON CONFLICT (delivery_id) DO NOTHING;
