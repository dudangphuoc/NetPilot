-- copilot:query BindingSet :exec
INSERT INTO tasks_github.project_bindings (workspace_id, global_connection_id, updated_by, updated_at)
VALUES (@workspace_id, @global_connection_id, @updated_by, @now)
ON CONFLICT (workspace_id) DO UPDATE SET global_connection_id = EXCLUDED.global_connection_id, updated_by = EXCLUDED.updated_by,
    updated_at = EXCLUDED.updated_at;
