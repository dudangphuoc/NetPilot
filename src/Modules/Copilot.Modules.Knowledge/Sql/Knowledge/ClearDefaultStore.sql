-- copilot:query ClearDefaultStore :exec
-- copilot:no-workspace only instance stores can be the default
UPDATE knowledge.stores SET is_default = false, updated_at = @now WHERE is_default AND deleted_at IS NULL AND id <> @id;
