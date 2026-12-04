-- copilot:query GlobalList :many
-- copilot:no-workspace global connections belong to the instance (plan 13 D12); secrets are never selected. Last and next poll span every
-- repo of the workspaces bound to the connection.
SELECT g.id, g.name, g.kind, coalesce(g.app_id, '') AS app_id, coalesce(g.client_id, '') AS client_id, coalesce(g.token_login, '') AS token_login,
       g.client_secret IS NOT NULL AS client_secret_saved, g.updated_at,
       (SELECT count(*)::int FROM tasks_github.project_bindings b WHERE b.global_connection_id = g.id) AS projects,
       g.webhook_secret IS NOT NULL AS webhook_secret_saved, g.poll_minutes,
       (SELECT max(s.finished_at) FROM tasks_github.sync_runs s JOIN tasks_github.project_bindings b ON b.workspace_id = s.workspace_id
        WHERE b.global_connection_id = g.id AND s.status = 'succeeded') AS last_synced_at,
       (SELECT min(r.next_sync_at) FROM tasks_github.repos r JOIN tasks_github.project_bindings b ON b.workspace_id = r.workspace_id
        WHERE b.global_connection_id = g.id) AS next_sync_at
FROM tasks_github.global_connections g ORDER BY g.name;
