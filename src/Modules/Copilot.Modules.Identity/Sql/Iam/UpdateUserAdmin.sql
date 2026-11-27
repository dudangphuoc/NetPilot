-- copilot:query UpdateUserAdmin :exec
-- copilot:no-workspace instance admins only: identity fields and access flags of one user
UPDATE iam.users SET name = @name, email = @email, is_instance_admin = @is_instance_admin, admin_dashboard = @admin_dashboard WHERE id = @id;
