-- copilot:query DeletePack :scalar
-- Returns the object key to delete from the object store (NULL when the pack was inline or missing).
DELETE FROM knowledge.packs WHERE workspace_id = @workspace_id AND source_id = @source_id RETURNING blob_key;
