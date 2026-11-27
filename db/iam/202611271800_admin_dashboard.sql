-- DevTools is now Admin Dashboard (C-40): the access flag follows the name.
ALTER TABLE iam.users RENAME COLUMN devtools TO admin_dashboard;
