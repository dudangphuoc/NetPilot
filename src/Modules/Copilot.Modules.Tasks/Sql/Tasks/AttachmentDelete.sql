-- copilot:query AttachmentDelete :exec
UPDATE tasks.item_attachments SET deleted_at = @now WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
