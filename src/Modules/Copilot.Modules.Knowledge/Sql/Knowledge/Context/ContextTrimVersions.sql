-- copilot:query ContextTrimVersions :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Keeps the newest @keep versions of the item (C-56 D10).
DELETE FROM knowledge.context_item_versions v
WHERE v.item_id = @item_id
  AND v.version <= (SELECT max(x.version) FROM knowledge.context_item_versions x WHERE x.item_id = @item_id) - @keep;
