-- copilot:query ContextBumpPack :exec
-- copilot:no-workspace pack version + 1 after an item was added, changed or deleted (C-56 D10)
UPDATE knowledge.context_packs SET version = version + 1, updated_at = @now WHERE id = @id AND deleted_at IS NULL;
