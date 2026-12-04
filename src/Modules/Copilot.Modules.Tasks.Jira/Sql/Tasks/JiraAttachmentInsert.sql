-- copilot:query JiraAttachmentInsert :exec
-- 0 rows: this Jira attachment is already on the task.
INSERT INTO tasks.item_attachments (id, workspace_id, item_id, file_id, name, media_type, size_bytes, inline, created_by, created_at, source, external_id)
VALUES (@id, @workspace_id, @item_id, @file_id, @name, @media_type, @size_bytes, @inline, NULL, @now, 'jira', @external_id)
ON CONFLICT (workspace_id, item_id, source, external_id) WHERE external_id IS NOT NULL DO NOTHING;
