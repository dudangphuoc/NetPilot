-- copilot:query UpdateEntryBody :exec
-- Optimistic on revision; read-only (generated) entries never match.
UPDATE tasks_history.entries SET body = @body, revision = revision + 1, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND editable AND revision = @revision;
