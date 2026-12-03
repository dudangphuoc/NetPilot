-- copilot:query EnqueueInbox :exec
-- Repeated events of one issue collapse into one row; the latest event wins and the row becomes due again. remote_updated keeps
-- the newest Jira "updated" of the collapsed events, or NULL as soon as one of them did not carry it.
INSERT INTO tasks_jira.inbox (id, workspace_id, connection_id, jira_id, event, received_at, attempts, next_at, last_error, remote_updated)
VALUES (@id, @workspace_id, @connection_id, @jira_id, @event_name, @now, 0, @now, '', @remote_updated)
ON CONFLICT (workspace_id, connection_id, jira_id) DO UPDATE
SET event = EXCLUDED.event, received_at = EXCLUDED.received_at, attempts = 0, next_at = EXCLUDED.next_at,
    remote_updated = CASE WHEN tasks_jira.inbox.remote_updated IS NULL OR EXCLUDED.remote_updated IS NULL THEN NULL
                          ELSE GREATEST(tasks_jira.inbox.remote_updated, EXCLUDED.remote_updated) END;
