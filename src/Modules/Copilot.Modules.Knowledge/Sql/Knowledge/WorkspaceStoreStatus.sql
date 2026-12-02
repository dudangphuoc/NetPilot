-- copilot:query WorkspaceStoreStatus :one
-- The store a workspace uses, a running move, and its usage (chunks of live sources, bytes of packs).
SELECT coalesce(w.store_id, d.id) AS store_id, coalesce(cur.name, d.name) AS store_name, coalesce(w.state, 'active') AS state,
       w.target_store_id, coalesce(t.name, '') AS target_store_name, coalesce(w.sources_total, 0) AS sources_total,
       coalesce(w.sources_done, 0) AS sources_done, coalesce(w.error, '') AS error, w.updated_at,
       (SELECT coalesce(sum(chunks), 0) FROM knowledge.sources WHERE workspace_id = @workspace_id AND deleted_at IS NULL)::bigint AS chunks,
       (SELECT coalesce(sum(bytes), 0) FROM knowledge.packs WHERE workspace_id = @workspace_id)::bigint AS pack_bytes
FROM (SELECT 1) one
LEFT JOIN knowledge.workspace_stores w ON w.workspace_id = @workspace_id
LEFT JOIN knowledge.stores cur ON cur.id = w.store_id
LEFT JOIN knowledge.stores t ON t.id = w.target_store_id
LEFT JOIN knowledge.stores d ON w.workspace_id IS NULL AND d.is_default AND d.deleted_at IS NULL AND d.workspace_id IS NULL;
