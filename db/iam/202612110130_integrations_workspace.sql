-- Hidden workspace that owns global integrations (plan 13 D17): kind 'integrations', never listed. Its id is the constant
-- GlobalIntegrations.WorkspaceId. integrations_admin is added here too when plan 13 W1 (user status) has not run yet.
ALTER TABLE iam.workspaces DROP CONSTRAINT workspaces_kind_check;
ALTER TABLE iam.workspaces ADD CONSTRAINT workspaces_kind_check CHECK (kind IN ('standard', 'project', 'integrations'));

INSERT INTO iam.workspaces (id, slug, name, created_at, kind)
VALUES ('62a543cc-6576-4ef2-8315-96c777122c19', 'integrations-62a543cc', 'Integrations', now(), 'integrations')
ON CONFLICT (id) DO NOTHING;

ALTER TABLE iam.users ADD COLUMN IF NOT EXISTS integrations_admin boolean NOT NULL DEFAULT false;
