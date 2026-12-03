-- copilot:query InsertGlobalDelivery :exec
-- copilot:no-workspace a delivery signed with the secret of one global connection; the worker fans it out to the workspaces bound to it.
INSERT INTO tasks_github.deliveries (id, delivery_id, event, payload, received_at, next_at, global_connection_id)
VALUES (@id, @delivery_id, @event_name, @payload::jsonb, @now, @now, @global_connection_id)
ON CONFLICT (delivery_id) DO NOTHING;
