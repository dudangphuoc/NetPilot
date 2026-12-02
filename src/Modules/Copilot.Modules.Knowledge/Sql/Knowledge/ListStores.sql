-- copilot:query ListStores :many
-- Instance stores plus those owned by @workspace_id (NULL = instance stores only). workspaces = workspaces whose vectors
-- live there (a row in workspace_stores, or no row and sources while it is the default).
SELECT s.id, s.workspace_id, s.kind, s.name, s.endpoint, s.collection, s.secret_hint, s.is_default, s.created_at,
       ((SELECT count(*) FROM knowledge.workspace_stores w WHERE w.store_id = s.id)
        + CASE WHEN s.is_default THEN (SELECT count(DISTINCT src.workspace_id) FROM knowledge.sources src
                                       WHERE src.deleted_at IS NULL AND NOT src.instance_wide
                                         AND NOT EXISTS (SELECT 1 FROM knowledge.workspace_stores w WHERE w.workspace_id = src.workspace_id))
               ELSE 0 END)::int AS workspaces
FROM knowledge.stores s
WHERE s.deleted_at IS NULL AND (s.workspace_id IS NULL OR s.workspace_id = @workspace_id::uuid)
ORDER BY s.workspace_id NULLS FIRST, s.is_default DESC, s.created_at, s.id;
