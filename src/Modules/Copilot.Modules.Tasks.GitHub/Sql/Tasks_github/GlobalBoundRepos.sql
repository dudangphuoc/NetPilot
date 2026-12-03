-- copilot:query GlobalBoundRepos :many
-- copilot:no-workspace connection test of a global token: the repos of every workspace bound to it.
SELECT DISTINCT r.owner, r.name
FROM tasks_github.repos r JOIN tasks_github.project_bindings b ON b.workspace_id = r.workspace_id
WHERE b.global_connection_id = @global_connection_id ORDER BY r.owner, r.name LIMIT 100;
