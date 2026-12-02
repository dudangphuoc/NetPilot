-- copilot:query ContextPackInUse :scalar
-- copilot:no-workspace a live connector of any workspace targeting this pack blocks its deletion (C-56 D22)
SELECT EXISTS (SELECT 1 FROM knowledge.connectors c WHERE c.context_pack_id = @id AND c.deleted_at IS NULL);
