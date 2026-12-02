-- copilot:query ContextDetachConnector :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
UPDATE knowledge.context_items SET connector_id = NULL
WHERE pack_id = @pack_id AND connector_id = @connector_id AND deleted_at IS NULL;
