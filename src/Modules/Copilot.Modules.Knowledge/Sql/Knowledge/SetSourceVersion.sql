-- copilot:query SetSourceVersion :exec
-- Same content under a new version (C-55 D3 b): only the version moves, nothing is re-embedded.
UPDATE knowledge.sources SET version = @version
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
