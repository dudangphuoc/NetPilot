-- copilot:query ContextUpdatePack :exec
-- Editable pack fields; layer, workspace_id and owner never change (C-56 D7).
UPDATE knowledge.context_packs
SET name = @name, title = @title, description = @description, auto_inject = @auto_inject, mcp_server = @mcp_server, version = version + 1, updated_at = @now
WHERE id = @id AND workspace_id IS NOT DISTINCT FROM @workspace_id AND deleted_at IS NULL;
