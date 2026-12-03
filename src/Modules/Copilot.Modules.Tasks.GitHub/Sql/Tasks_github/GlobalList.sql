-- copilot:query GlobalList :many
-- copilot:no-workspace global connections belong to the instance (plan 13 D12); secrets are never selected.
SELECT g.id, g.name, g.kind, coalesce(g.app_id, '') AS app_id, coalesce(g.client_id, '') AS client_id, coalesce(g.token_login, '') AS token_login,
       g.client_secret IS NOT NULL AS client_secret_saved, g.updated_at,
       (SELECT count(*)::int FROM tasks_github.project_bindings b WHERE b.global_connection_id = g.id) AS projects
FROM tasks_github.global_connections g ORDER BY g.name;
