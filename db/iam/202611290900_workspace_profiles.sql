-- Workspace profile (C-48): who the assistant is and who made it, per workspace. The dynamic expert reads it
-- ({{profile.about}}) to answer "who are you / who made you"; the main workspace's profile can be shown on the landing
-- page. Sections are titled blocks of the profile (project, experience, contact…), in order.
CREATE TABLE iam.workspace_profiles (
    workspace_id    uuid PRIMARY KEY REFERENCES iam.workspaces (id),
    assistant_name  text        NOT NULL DEFAULT '' CHECK (length(assistant_name) <= 80),
    creator_name    text        NOT NULL DEFAULT '' CHECK (length(creator_name) <= 120),
    creator_title   text        NOT NULL DEFAULT '' CHECK (length(creator_title) <= 160),
    about           text        NOT NULL DEFAULT '' CHECK (length(about) <= 8000),
    website_url     text        NOT NULL DEFAULT '' CHECK (length(website_url) <= 300),
    repo_url        text        NOT NULL DEFAULT '' CHECK (length(repo_url) <= 300),
    contact_email   text        NOT NULL DEFAULT '' CHECK (length(contact_email) <= 254),
    show_on_landing boolean     NOT NULL DEFAULT false,
    updated_by      uuid REFERENCES iam.users (id),
    updated_at      timestamptz NOT NULL
);

CREATE TABLE iam.workspace_profile_sections (
    workspace_id uuid    NOT NULL REFERENCES iam.workspace_profiles (workspace_id) ON DELETE CASCADE,
    ordinal      integer NOT NULL CHECK (ordinal >= 0),
    title        text    NOT NULL CHECK (length(title) BETWEEN 1 AND 120),
    body         text    NOT NULL CHECK (length(body) <= 4000),
    PRIMARY KEY (workspace_id, ordinal)
);
