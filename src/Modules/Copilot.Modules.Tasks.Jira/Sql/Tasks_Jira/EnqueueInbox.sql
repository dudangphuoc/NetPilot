-- copilot:query EnqueueInbox :exec
-- Repeated events of one issue collapse into one row; the latest event wins and the row becomes due again.
INSERT INTO tasks_jira.inbox (id, workspace_id, connection_id, jira_id, event, received_at, attempts, next_at, last_error)
VALUES (@id, @workspace_id, @connection_id, @jira_id, @event_name, @now, 0, @now, '')
ON CONFLICT (workspace_id, connection_id, jira_id) DO UPDATE
SET event = EXCLUDED.event, received_at = EXCLUDED.received_at, attempts = 0, next_at = EXCLUDED.next_at;
