-- copilot:query AttachmentInsert :exec
INSERT INTO tasks.item_attachments (id, workspace_id, item_id, file_id, name, media_type, size_bytes, inline, created_by, created_at)
VALUES (@id, @workspace_id, @item_id, @file_id, @name, @media_type, @size_bytes, @inline, @created_by, @now);
