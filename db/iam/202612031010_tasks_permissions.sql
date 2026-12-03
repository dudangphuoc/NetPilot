-- Task management permissions (C-57, D6): owner keeps '*' (tasks.merge only through it, Q16b); admin reads, writes,
-- administers and reads quality; developer and member read and write tasks (Q14).
INSERT INTO iam.role_permissions (role, permission)
SELECT r.role, r.permission
FROM (VALUES ('admin', 'tasks.read'), ('admin', 'tasks.write'), ('admin', 'tasks.admin'), ('admin', 'tasks.quality.read'),
             ('developer', 'tasks.read'), ('developer', 'tasks.write'),
             ('member', 'tasks.read'), ('member', 'tasks.write')) AS r(role, permission)
WHERE EXISTS (SELECT 1 FROM iam.roles WHERE name = r.role)
ON CONFLICT DO NOTHING;
