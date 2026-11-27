-- Roles v2 (C-42): four built-in roles (owner, admin, developer, member) and a role → permission matrix stored here so
-- instance admins can change it and add roles later. Old roles map down: builder → developer, approver/viewer → member.
-- Invites: a code joins a workspace (sign-up with a code lands in the inviter's workspace instead of a personal one).
CREATE TABLE iam.roles (
    name        text PRIMARY KEY CHECK (name ~ '^[a-z][a-z0-9-]{1,31}$'),
    label       text        NOT NULL,
    builtin     boolean     NOT NULL DEFAULT false,
    position    integer     NOT NULL DEFAULT 100,
    created_at  timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE iam.role_permissions (
    role       text NOT NULL REFERENCES iam.roles (name) ON DELETE CASCADE,
    permission text NOT NULL,
    PRIMARY KEY (role, permission)
);
INSERT INTO iam.roles (name, label, builtin, position) VALUES
    ('owner', 'Owner', true, 0), ('admin', 'Admin', true, 10), ('developer', 'Developer', true, 20), ('member', 'Member', true, 30);
INSERT INTO iam.role_permissions (role, permission) VALUES
    ('owner', '*'),
    ('admin', 'workspace.read'), ('admin', 'dashboard.open'), ('admin', 'run.read'), ('admin', 'run.read.dev'), ('admin', 'usage.read'),
    ('admin', 'agent.write'), ('admin', 'tool.write'), ('admin', 'knowledge.manage'), ('admin', 'provider.write'), ('admin', 'gov.write'),
    ('admin', 'gov.approve'), ('admin', 'workspace.manage'), ('admin', 'member.manage'), ('admin', 'embed.manage'),
    ('developer', 'workspace.read'), ('developer', 'dashboard.open'), ('developer', 'run.read.dev'), ('developer', 'agent.write'),
    ('developer', 'tool.write'), ('developer', 'knowledge.manage'),
    ('member', 'workspace.read');
UPDATE iam.members SET role = CASE role WHEN 'builder' THEN 'developer' WHEN 'approver' THEN 'member' WHEN 'viewer' THEN 'member' ELSE role END;
ALTER TABLE iam.members ADD CONSTRAINT members_role FOREIGN KEY (role) REFERENCES iam.roles (name) ON UPDATE CASCADE;

CREATE TABLE iam.invites (
    code         text PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    role         text        NOT NULL REFERENCES iam.roles (name) ON UPDATE CASCADE,
    created_by   uuid        NOT NULL REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    expires_at   timestamptz,
    max_uses     integer,
    uses         integer     NOT NULL DEFAULT 0,
    revoked_at   timestamptz
);
CREATE INDEX invites_workspace ON iam.invites (workspace_id, created_at DESC);
