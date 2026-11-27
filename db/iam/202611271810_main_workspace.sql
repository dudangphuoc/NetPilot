-- The default workspace is "main" (C-40): <domain> without a sub-domain opens it. The first instance's "demo" becomes
-- "main" unless a "main" already exists.
UPDATE iam.workspaces SET slug = 'main', name = CASE WHEN lower(name) = 'demo' THEN 'Main' ELSE name END
WHERE slug = 'demo' AND NOT EXISTS (SELECT 1 FROM iam.workspaces WHERE slug = 'main');
