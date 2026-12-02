-- copilot:query RunTouchItems :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Items put into a run are in use (C-56 D15, D23): write last_used_at at most once an hour, and always clear stale.
UPDATE knowledge.context_items SET last_used_at = @now, stale = false
WHERE id = ANY(@ids::uuid[]) AND deleted_at IS NULL
  AND (stale OR last_used_at IS NULL OR last_used_at < @now - interval '1 hour');
