-- copilot:query RequeueSource :exec
UPDATE knowledge.sources SET status = 'queued', stage = '', error = '', chunks = 0, entities = 0, relations = 0, locked_at = NULL, updated_at = @now
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL AND status <> 'processing';
