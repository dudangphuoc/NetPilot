-- copilot:query GetUser :one
SELECT id, email, name, is_instance_admin, admin_dashboard, language, timezone, job_title, instructions, avatar_file_id, created_at
FROM iam.users WHERE id = @id AND disabled_at IS NULL;
