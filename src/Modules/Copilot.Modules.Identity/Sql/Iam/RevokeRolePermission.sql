-- copilot:query RevokeRolePermission :exec
-- copilot:no-workspace instance admins only
DELETE FROM iam.role_permissions WHERE role = @role AND permission = @permission;
