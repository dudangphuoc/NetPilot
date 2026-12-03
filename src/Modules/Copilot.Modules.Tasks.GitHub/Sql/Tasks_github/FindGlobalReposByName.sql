-- copilot:query FindGlobalReposByName :many
-- copilot:no-workspace a global delivery reaches only repos of that name in workspaces bound to the connection that signed it, and when the
-- payload names an App installation, only repos bound through that installation (plan 13 D15).
SELECT r.workspace_id, r.id
FROM tasks_github.repos r JOIN tasks_github.project_bindings b ON b.workspace_id = r.workspace_id
WHERE b.global_connection_id = @global_connection_id AND lower(r.owner) = lower(@owner) AND lower(r.name) = lower(@name)
  AND (@installation_id::bigint IS NULL OR r.installation_id = @installation_id);
