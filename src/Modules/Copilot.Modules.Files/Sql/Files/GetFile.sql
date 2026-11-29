-- copilot:query GetFile :one
-- copilot:no-workspace files are owned by the user; the owner reads them from any workspace they are in
SELECT id, workspace_id, name, media_type, size_bytes, source, created_at, content, blob_key
FROM files.files WHERE id = @id AND user_id = @user_id AND deleted_at IS NULL;
