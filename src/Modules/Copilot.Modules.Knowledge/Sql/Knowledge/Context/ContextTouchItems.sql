-- copilot:query ContextTouchItems :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- C-56 D15: last use at most once an hour per item; using an item clears stale.
UPDATE knowledge.context_items SET last_used_at = @now, stale = false
WHERE id = ANY(@ids) AND deleted_at IS NULL AND (stale OR last_used_at IS NULL OR last_used_at < @now - interval '1 hour');
