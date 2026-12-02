-- copilot:query DeleteStore :exec
UPDATE knowledge.stores SET deleted_at = @now, updated_at = @now
WHERE id = @id AND deleted_at IS NULL AND kind <> 'builtin' AND NOT is_default AND workspace_id IS NOT DISTINCT FROM @workspace_id::uuid
  AND NOT EXISTS (SELECT 1 FROM knowledge.workspace_stores w WHERE w.store_id = @id OR w.target_store_id = @id);
