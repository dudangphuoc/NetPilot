-- copilot:query UpdateProfile :exec
UPDATE iam.users SET name = @name, language = @language, timezone = @timezone, job_title = @job_title, instructions = @instructions,
    avatar_file_id = @avatar_file_id
WHERE id = @id AND disabled_at IS NULL;
