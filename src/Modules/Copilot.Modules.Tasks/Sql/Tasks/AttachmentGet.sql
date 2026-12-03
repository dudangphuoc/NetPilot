-- copilot:query AttachmentGet :one
SELECT id, item_id, file_id, name, media_type, size_bytes, inline, created_by, created_at
FROM tasks.item_attachments
WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
