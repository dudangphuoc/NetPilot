-- copilot:query GetUser :one
SELECT id, email, name, is_instance_admin FROM iam.users WHERE id = @id AND disabled_at IS NULL;
