-- Task management core (C-57): projects, items, field-level events, comments, worklogs, people and per-workspace
-- feature policies. Every change of an item goes through ItemWriter and leaves one item_events row per field.
-- project_id may be null (Q12); deleted_remote_at marks an item whose Jira issue was deleted, nothing is deleted across (Q20).
CREATE SCHEMA tasks;

CREATE TABLE tasks.projects (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    key          text        NOT NULL CHECK (key ~ '^[A-Z][A-Z0-9_]{0,19}$'),
    name         text        NOT NULL CHECK (length(name) BETWEEN 1 AND 200),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, key),
    UNIQUE (workspace_id, id)
);

CREATE TABLE tasks.people (
    id              uuid PRIMARY KEY,
    workspace_id    uuid        NOT NULL REFERENCES iam.workspaces (id),
    user_id         uuid REFERENCES iam.users (id),
    display_name    text        NOT NULL CHECK (length(display_name) BETWEEN 1 AND 200),
    email           text CHECK (email IS NULL OR length(email) <= 254),
    jira_account_id text CHECK (jira_account_id IS NULL OR length(jira_account_id) <= 128),
    github_login    text CHECK (github_login IS NULL OR length(github_login) <= 64),
    created_at      timestamptz NOT NULL,
    updated_at      timestamptz NOT NULL,
    UNIQUE (workspace_id, id)
);
CREATE UNIQUE INDEX people_user ON tasks.people (workspace_id, user_id) WHERE user_id IS NOT NULL;
CREATE UNIQUE INDEX people_jira ON tasks.people (workspace_id, jira_account_id) WHERE jira_account_id IS NOT NULL;
CREATE UNIQUE INDEX people_github ON tasks.people (workspace_id, lower(github_login)) WHERE github_login IS NOT NULL;

CREATE TABLE tasks.key_counters (
    workspace_id uuid    NOT NULL REFERENCES iam.workspaces (id),
    prefix       text    NOT NULL,
    last_number  integer NOT NULL,
    PRIMARY KEY (workspace_id, prefix)
);

CREATE TABLE tasks.items (
    id                 uuid PRIMARY KEY,
    workspace_id       uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id         uuid,
    key                text        NOT NULL CHECK (length(key) BETWEEN 1 AND 64),
    title              text        NOT NULL CHECK (length(title) BETWEEN 1 AND 500),
    description        text        NOT NULL DEFAULT '' CHECK (length(description) <= 100000),
    status             text        NOT NULL CHECK (length(status) BETWEEN 1 AND 60),
    status_category    text        NOT NULL DEFAULT 'todo' CHECK (status_category IN ('todo', 'in_progress', 'done')),
    assignee_person_id uuid,
    reporter_person_id uuid,
    priority           text CHECK (priority IS NULL OR length(priority) BETWEEN 1 AND 40),
    due_at             timestamptz,
    estimate_seconds   integer CHECK (estimate_seconds IS NULL OR estimate_seconds >= 0),
    story_points       numeric(8, 2) CHECK (story_points IS NULL OR story_points >= 0),
    labels             text[]      NOT NULL DEFAULT '{}',
    deleted_remote_at  timestamptz,
    created_at         timestamptz NOT NULL,
    updated_at         timestamptz NOT NULL,
    version            integer     NOT NULL DEFAULT 1,
    UNIQUE (workspace_id, key),
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id),
    FOREIGN KEY (workspace_id, assignee_person_id) REFERENCES tasks.people (workspace_id, id),
    FOREIGN KEY (workspace_id, reporter_person_id) REFERENCES tasks.people (workspace_id, id)
);
CREATE INDEX items_workspace ON tasks.items (workspace_id, id DESC);
CREATE INDEX items_project ON tasks.items (workspace_id, project_id, id DESC) WHERE project_id IS NOT NULL;
CREATE INDEX items_assignee ON tasks.items (workspace_id, assignee_person_id, id DESC) WHERE assignee_person_id IS NOT NULL;
CREATE INDEX items_status ON tasks.items (workspace_id, status, id DESC);

CREATE TABLE tasks.item_events (
    id              uuid PRIMARY KEY,
    item_id         uuid        NOT NULL,
    workspace_id    uuid        NOT NULL REFERENCES iam.workspaces (id),
    field           text        NOT NULL CHECK (length(field) BETWEEN 1 AND 60),
    old             jsonb,
    new             jsonb,
    source          text        NOT NULL CHECK (source IN ('copilot', 'jira', 'github')),
    actor_person_id uuid,
    at              timestamptz NOT NULL,
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id),
    FOREIGN KEY (workspace_id, actor_person_id) REFERENCES tasks.people (workspace_id, id)
);
CREATE INDEX item_events_item ON tasks.item_events (workspace_id, item_id, at DESC);
CREATE INDEX item_events_workspace ON tasks.item_events (workspace_id, at DESC);

CREATE TABLE tasks.item_comments (
    id               uuid PRIMARY KEY,
    item_id          uuid        NOT NULL,
    workspace_id     uuid        NOT NULL REFERENCES iam.workspaces (id),
    author_person_id uuid,
    body             text        NOT NULL CHECK (length(body) <= 100000),
    source           text        NOT NULL CHECK (source IN ('copilot', 'jira', 'github')),
    external_id      text,
    at               timestamptz NOT NULL,
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id),
    FOREIGN KEY (workspace_id, author_person_id) REFERENCES tasks.people (workspace_id, id)
);
CREATE INDEX item_comments_item ON tasks.item_comments (workspace_id, item_id, at);
CREATE UNIQUE INDEX item_comments_external ON tasks.item_comments (workspace_id, source, external_id) WHERE external_id IS NOT NULL;

CREATE TABLE tasks.item_worklogs (
    id           uuid PRIMARY KEY,
    item_id      uuid        NOT NULL,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    person_id    uuid,
    seconds      integer     NOT NULL CHECK (seconds >= 0),
    started_at   timestamptz NOT NULL,
    source       text        NOT NULL CHECK (source IN ('copilot', 'jira', 'github')),
    external_id  text,
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id),
    FOREIGN KEY (workspace_id, person_id) REFERENCES tasks.people (workspace_id, id)
);
CREATE INDEX item_worklogs_item ON tasks.item_worklogs (workspace_id, item_id, started_at);
CREATE INDEX item_worklogs_person ON tasks.item_worklogs (workspace_id, person_id, started_at);
CREATE UNIQUE INDEX item_worklogs_external ON tasks.item_worklogs (workspace_id, source, external_id) WHERE external_id IS NOT NULL;

CREATE TABLE tasks.feature_policies (
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    feature      text        NOT NULL CHECK (feature ~ '^tasks(-[a-z]+)?$'),
    enabled      boolean     NOT NULL DEFAULT false,
    settings     jsonb       NOT NULL DEFAULT '{}',
    updated_by   uuid REFERENCES iam.users (id),
    updated_at   timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, feature)
);
