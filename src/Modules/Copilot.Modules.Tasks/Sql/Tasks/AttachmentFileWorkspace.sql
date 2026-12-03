-- copilot:query AttachmentFileWorkspace :scalar
-- copilot:no-workspace lookup by file id for /files/{id} (plan 13 D53); the caller then requires read access to the returned project workspace.
SELECT workspace_id FROM tasks.item_attachments WHERE file_id = @file_id AND deleted_at IS NULL ORDER BY created_at LIMIT 1;
