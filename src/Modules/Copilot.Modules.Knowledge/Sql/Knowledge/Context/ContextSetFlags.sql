-- copilot:query ContextSetFlags :exec
-- copilot:no-workspace items are reached through a pack checked by ContextAccess
-- Only the manual flags changed (values identical): no new version (C-56 D10).
UPDATE knowledge.context_items SET kind_manual = @kind_manual, summary_manual = @summary_manual, summary_source_sha256 = @summary_source_sha256
WHERE id = @id AND deleted_at IS NULL;
