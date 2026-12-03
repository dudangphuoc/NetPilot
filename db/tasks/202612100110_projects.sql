-- Task projects (C-63, D4, D10): a project is shared with users, not with a workspace. project_members is the source of
-- truth; iam.members of the hidden workspace is a copy written in the same transaction (owner, admin, write → developer, read → viewer).
ALTER TABLE tasks.projects
    ADD COLUMN short_description text NOT NULL DEFAULT '' CHECK (length(short_description) <= 300),
    ADD COLUMN readme text NOT NULL DEFAULT '' CHECK (length(readme) <= 100000),
    ADD COLUMN default_repo_owner text,
    ADD COLUMN default_repo_name text,
    ADD COLUMN template text NOT NULL DEFAULT 'none'
        CHECK (template IN ('none', 'team_planning', 'kanban', 'feature_release', 'bug_tracker', 'blank_table', 'blank_board', 'blank_roadmap')),
    ADD COLUMN created_by uuid NOT NULL REFERENCES iam.users (id),
    ADD COLUMN closed_at timestamptz,
    ADD COLUMN bot_connection_id uuid,
    ADD COLUMN bot_model text,
    ADD CONSTRAINT projects_default_repo CHECK ((default_repo_owner IS NULL) = (default_repo_name IS NULL)),
    ADD CONSTRAINT projects_one_per_workspace UNIQUE (workspace_id);

CREATE TABLE tasks.project_members (
    project_id uuid        NOT NULL REFERENCES tasks.projects (id) ON DELETE CASCADE,
    user_id    uuid        NOT NULL REFERENCES iam.users (id),
    role       text        NOT NULL CHECK (role IN ('owner', 'admin', 'write', 'read')),
    added_by   uuid REFERENCES iam.users (id),
    added_at   timestamptz NOT NULL,
    PRIMARY KEY (project_id, user_id)
);
CREATE INDEX project_members_user ON tasks.project_members (user_id);
CREATE UNIQUE INDEX project_members_one_owner ON tasks.project_members (project_id) WHERE role = 'owner';
