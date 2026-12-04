-- copilot:query GetWorkspaceFileInfo :one
-- Metadata of a live file of a workspace (task attachments check size and workspace before linking, plan 13 D53).
SELECT id, workspace_id, name, media_type, size_bytes, source, created_at
FROM files.files WHERE id = @id AND workspace_id = @workspace_id AND deleted_at IS NULL;
