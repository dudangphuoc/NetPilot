-- copilot:query NotifyTaskEvent :exec
-- Tells every node that a project changed (LISTEN copilot_task_event, C-64); delivered on commit.
SELECT pg_notify('copilot_task_event', @payload);
