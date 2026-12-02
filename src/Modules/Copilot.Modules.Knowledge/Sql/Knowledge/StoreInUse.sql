-- copilot:query StoreInUse :scalar
-- copilot:no-workspace whether any workspace uses or moves to the store (the default store is always in use)
SELECT EXISTS (SELECT 1 FROM knowledge.workspace_stores w WHERE w.store_id = @id OR w.target_store_id = @id)
    OR EXISTS (SELECT 1 FROM knowledge.stores s WHERE s.id = @id AND s.is_default);
