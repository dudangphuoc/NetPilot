-- copilot:query ListRolePermissions :many
-- copilot:no-workspace the whole role → permission matrix (cached by RoleMatrix)
SELECT role, permission FROM iam.role_permissions ORDER BY role, permission;
