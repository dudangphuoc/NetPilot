-- copilot:query GetRepo :one
SELECT r.id, r.installation_id, r.owner, r.name, r.allowed_methods, r.next_sync_at, r.updated_at, NULL::text AS last_status, NULL::text AS last_error,
       NULL::timestamptz AS last_synced_at
FROM tasks_github.repos r
WHERE r.workspace_id = @workspace_id AND r.id = @id;
