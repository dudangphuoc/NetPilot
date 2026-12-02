-- copilot:query ContextCountItems :scalar
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
SELECT count(*)::int FROM knowledge.context_items i WHERE i.pack_id = @pack_id AND i.deleted_at IS NULL;
