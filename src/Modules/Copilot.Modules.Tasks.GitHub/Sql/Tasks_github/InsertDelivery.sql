-- copilot:query InsertDelivery :exec
-- GitHub redelivers with the same X-GitHub-Delivery id; a repeat is accepted and ignored. workspace_id: the workspace whose App or token webhook
-- secret signed it (plan 11 D23).
INSERT INTO tasks_github.deliveries (id, delivery_id, event, payload, received_at, next_at, workspace_id)
VALUES (@id, @delivery_id, @event_name, @payload::jsonb, @now, @now, @workspace_id)
ON CONFLICT (delivery_id) DO NOTHING;
