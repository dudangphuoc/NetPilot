-- copilot:query InsertUser :exec
INSERT INTO iam.users (id, email, name, is_instance_admin, created_at, email_verified_at)
VALUES (@id, @email, @name, @is_instance_admin, @now, @email_verified_at);
