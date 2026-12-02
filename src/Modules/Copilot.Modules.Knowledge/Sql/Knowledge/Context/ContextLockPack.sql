-- copilot:query ContextLockPack :scalar
-- copilot:no-workspace locks one live pack by id (already checked by ContextAccess) so item writes in a pack are serialized
SELECT p.id FROM knowledge.context_packs p WHERE p.id = @id AND p.deleted_at IS NULL FOR UPDATE;
