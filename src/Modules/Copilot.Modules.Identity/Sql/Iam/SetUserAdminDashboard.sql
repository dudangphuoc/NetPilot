-- copilot:query SetUserAdminDashboard :exec
-- copilot:no-workspace instance admins only (and sign-up for the new user)
UPDATE iam.users SET admin_dashboard = @admin_dashboard WHERE id = @id;
