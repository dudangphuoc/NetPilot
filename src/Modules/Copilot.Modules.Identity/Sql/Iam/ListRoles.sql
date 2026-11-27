-- copilot:query ListRoles :many
-- copilot:no-workspace instance-wide role catalogue (C-42)
SELECT name, label, builtin, position FROM iam.roles ORDER BY position, name;
