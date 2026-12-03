-- Task projects (C-63, D5): read-only role for project members with "read"; developer keeps tasks.write.
INSERT INTO iam.roles (name, label, builtin, position) VALUES ('viewer', 'Viewer', true, 40) ON CONFLICT (name) DO NOTHING;
INSERT INTO iam.role_permissions (role, permission) VALUES ('viewer', 'tasks.read'), ('developer', 'tasks.read'), ('developer', 'tasks.write')
ON CONFLICT DO NOTHING;
