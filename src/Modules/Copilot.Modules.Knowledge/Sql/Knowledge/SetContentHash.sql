-- copilot:query SetContentHash :exec
UPDATE knowledge.sources SET content_hash = @content_hash WHERE workspace_id = @workspace_id AND id = @id;
