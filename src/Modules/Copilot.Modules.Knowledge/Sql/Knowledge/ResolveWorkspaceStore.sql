-- copilot:query ResolveWorkspaceStore :one
-- The store a workspace reads and writes (its workspace_stores row, else the default store) and the move target, if any.
SELECT coalesce(w.store_id, d.id, '00000000-0000-0000-0000-0000000000b1'::uuid) AS store_id, w.target_store_id,
       coalesce(w.state, 'active') AS state
FROM (SELECT 1) one
LEFT JOIN knowledge.workspace_stores w ON w.workspace_id = @workspace_id
LEFT JOIN knowledge.stores d ON w.workspace_id IS NULL AND d.is_default AND d.deleted_at IS NULL AND d.workspace_id IS NULL;
