-- copilot:query InsertRole :exec
-- copilot:no-workspace instance admins only
INSERT INTO iam.roles (name, label, builtin, position, created_at) VALUES (@name, @label, false, @position, @now);
