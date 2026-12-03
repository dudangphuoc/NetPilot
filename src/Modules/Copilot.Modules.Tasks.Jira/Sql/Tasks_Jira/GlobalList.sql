-- copilot:query GlobalList :many
-- copilot:no-workspace global connections belong to the instance (plan 13 D12); secrets are never selected.
SELECT g.id, g.name, g.base_url, g.auth_email, g.created_at, g.updated_at,
       (SELECT count(*)::int FROM tasks_jira.connections c WHERE c.global_connection_id = g.id) AS projects
FROM tasks_jira.global_connections g ORDER BY g.name;
