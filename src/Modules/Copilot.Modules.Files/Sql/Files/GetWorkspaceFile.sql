-- copilot:query GetWorkspaceFile :one
-- A live file of a workspace, for callers that already checked access to that workspace (task attachments, plan 13 D53).
SELECT id, workspace_id, name, media_type, size_bytes, source, created_at, content, blob_key
FROM files.files WHERE id = @id AND workspace_id = @workspace_id AND deleted_at IS NULL;
