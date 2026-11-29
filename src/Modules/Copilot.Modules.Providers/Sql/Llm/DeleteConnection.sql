-- copilot:query DeleteConnection :exec
-- copilot:no-workspace by id after ConnectionAccess checked the owner
UPDATE llm.connections SET deleted_at = @now, rotated_at = @now WHERE id = @id AND deleted_at IS NULL;
