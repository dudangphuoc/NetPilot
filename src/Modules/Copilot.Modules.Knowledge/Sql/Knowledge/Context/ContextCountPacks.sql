-- copilot:query ContextCountPacks :scalar
-- Live packs in one (layer, workspace, owner) for the 100-pack limit (C-56 D7).
SELECT count(*)::int FROM knowledge.context_packs p
WHERE p.layer = @layer AND p.workspace_id IS NOT DISTINCT FROM @workspace_id AND p.owner_user_id IS NOT DISTINCT FROM @owner_user_id AND p.deleted_at IS NULL;
