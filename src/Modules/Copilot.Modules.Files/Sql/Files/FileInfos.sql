-- copilot:query FileInfos :many
-- copilot:no-workspace files are owned by the user; the owner reads them from any workspace they are in
SELECT id, workspace_id, name, media_type, size_bytes, source, created_at
FROM files.files WHERE id = ANY(@ids) AND user_id = @user_id AND deleted_at IS NULL;
