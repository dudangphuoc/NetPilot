-- copilot:query GrantRolePermission :exec
-- copilot:no-workspace instance admins only
INSERT INTO iam.role_permissions (role, permission) VALUES (@role, @permission) ON CONFLICT DO NOTHING;
