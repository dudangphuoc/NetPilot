-- copilot:query ContextPackNameTaken :scalar
-- Another live pack with this name in the same (layer, workspace, owner).
SELECT EXISTS (SELECT 1 FROM knowledge.context_packs p
               WHERE p.layer = @layer AND p.workspace_id IS NOT DISTINCT FROM @workspace_id AND p.owner_user_id IS NOT DISTINCT FROM @owner_user_id
                 AND p.name = @name AND p.id <> @id AND p.deleted_at IS NULL);
