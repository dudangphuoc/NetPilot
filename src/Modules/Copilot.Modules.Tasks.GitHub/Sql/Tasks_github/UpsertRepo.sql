-- copilot:query UpsertRepo :scalar
-- A repo saved again keeps its id; the next reconciliation runs right away.
INSERT INTO tasks_github.repos (id, workspace_id, installation_id, owner, name, allowed_methods, next_sync_at, created_at, updated_at)
VALUES (@id, @workspace_id, @installation_id, @owner, @name, @allowed_methods, @now, @now, @now)
ON CONFLICT (workspace_id, lower(owner), lower(name)) DO UPDATE SET installation_id = EXCLUDED.installation_id, owner = EXCLUDED.owner,
    name = EXCLUDED.name, allowed_methods = EXCLUDED.allowed_methods, next_sync_at = EXCLUDED.next_sync_at, updated_at = EXCLUDED.updated_at
RETURNING id;
