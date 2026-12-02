-- copilot:query DeleteFile :scalar
-- copilot:no-workspace files are owned by the user
-- Soft delete; returns the object key so the caller removes the object (NULL: no row, or content kept in the row).
UPDATE files.files SET deleted_at = @now WHERE id = @id AND user_id = @user_id AND deleted_at IS NULL RETURNING blob_key;
