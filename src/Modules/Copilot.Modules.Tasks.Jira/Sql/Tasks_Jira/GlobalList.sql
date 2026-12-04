-- copilot:query GlobalList :many
-- copilot:no-workspace global connections belong to the instance (plan 13 D12); secrets are never selected. last_sync_at / next_run_at
-- summarise the project connections that point at it; last_error is the
-- error of the newest finished run (empty when it succeeded).
SELECT g.id, g.name, g.base_url, g.auth_email, g.created_at, g.updated_at,
       (SELECT count(*)::int FROM tasks_jira.connections c WHERE c.global_connection_id = g.id) AS projects,
       g.webhook, g.poll_minutes,
       (SELECT max(r.finished_at) FROM tasks_jira.connections c JOIN tasks_jira.sync_runs r ON r.workspace_id = c.workspace_id AND r.id = c.last_run_id
        WHERE c.global_connection_id = g.id) AS last_sync_at,
       (SELECT min(c.next_run_at) FROM tasks_jira.connections c WHERE c.global_connection_id = g.id AND c.enabled) AS next_run_at,
       coalesce((SELECT r.error FROM tasks_jira.connections c JOIN tasks_jira.sync_runs r ON r.workspace_id = c.workspace_id AND r.connection_id = c.id
                 WHERE c.global_connection_id = g.id AND r.finished_at IS NOT NULL ORDER BY r.finished_at DESC LIMIT 1), '') AS last_error
FROM tasks_jira.global_connections g ORDER BY g.name;
