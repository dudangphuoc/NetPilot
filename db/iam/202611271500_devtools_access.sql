-- Who may open DevTools: self sign-up users (C-38) use Chat only until an instance admin lets them in. Existing users
-- keep access, except those who only own the personal workspace sign-up created for them.
ALTER TABLE iam.users ADD COLUMN devtools boolean NOT NULL DEFAULT true;
UPDATE iam.users u SET devtools = false
WHERE NOT u.is_instance_admin
  AND EXISTS (SELECT 1 FROM iam.members m JOIN iam.workspaces w ON w.id = m.workspace_id
              WHERE m.user_id = u.id AND m.role = 'owner' AND w.name LIKE '% (cá nhân)')
  AND (SELECT count(*) FROM iam.members m WHERE m.user_id = u.id) = 1;
