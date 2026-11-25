-- copilot:query InsertUser :exec
INSERT INTO iam.users (id, email, name, is_instance_admin, created_at) VALUES (@id, @email, @name, @is_instance_admin, @now);
