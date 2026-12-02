-- copilot:query ContextMarkStale :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- C-56 D23: items unused since @cutoff are only marked, never deleted.
UPDATE knowledge.context_items SET stale = true
WHERE deleted_at IS NULL AND NOT stale AND coalesce(last_used_at, created_at) < @cutoff;
