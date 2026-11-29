-- copilot:query InsertFile :exec
INSERT INTO files.files (id, workspace_id, user_id, name, media_type, size_bytes, sha256, source, content, blob_key, created_at)
VALUES (@id, @workspace_id, @user_id, @name, @media_type, @size_bytes, @sha256, @source, @content, @blob_key, @now);
