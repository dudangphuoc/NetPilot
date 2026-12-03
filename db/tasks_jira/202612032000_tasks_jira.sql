-- Jira Cloud connection and import (C-57 W2). One connection = one Jira site + service account token (sealed with SecretBox,
-- owner = connection id) + JQL. The worker claims a due connection with a lease (C-55 pattern), reads issues updated since
-- the cursor and writes them through the tasks ItemWriter with source 'jira'. links remember which item mirrors which issue
-- and the last field snapshot both sides agreed on (base, used by the three-way merge in W3).
CREATE SCHEMA tasks_jira;

CREATE TABLE tasks_jira.connections (
    id                 uuid PRIMARY KEY,
    workspace_id       uuid        NOT NULL REFERENCES iam.workspaces (id),
    name               text        NOT NULL CHECK (length(name) BETWEEN 1 AND 100),
    base_url           text        NOT NULL CHECK (length(base_url) BETWEEN 8 AND 300),
    kind               text        NOT NULL DEFAULT 'cloud' CHECK (kind IN ('cloud')),
    auth_kind          text        NOT NULL DEFAULT 'token' CHECK (auth_kind IN ('token')),
    auth_email         text        NOT NULL CHECK (length(auth_email) BETWEEN 3 AND 254),
    secret             bytea       NOT NULL,
    key_version        integer     NOT NULL,
    jql                text        NOT NULL CHECK (length(jql) BETWEEN 1 AND 2000),
    story_point_field  text        NOT NULL DEFAULT '' CHECK (story_point_field = '' OR story_point_field ~ '^customfield_[0-9]{1,10}$'),
    issue_type         text        NOT NULL DEFAULT 'Task' CHECK (length(issue_type) BETWEEN 1 AND 60),
    cron               text        NOT NULL DEFAULT '*/5 * * * *',
    timezone           text        NOT NULL DEFAULT 'UTC',
    enabled            boolean     NOT NULL DEFAULT true,
    cursor             timestamptz,
    next_run_at        timestamptz,
    run_requested_at   timestamptz,
    locked_at          timestamptz,
    lease_id           uuid,
    last_run_id        uuid,
    created_by         uuid REFERENCES iam.users (id),
    created_at         timestamptz NOT NULL,
    updated_at         timestamptz NOT NULL,
    UNIQUE (workspace_id, name),
    UNIQUE (workspace_id, id)
);
CREATE INDEX connections_due ON tasks_jira.connections (next_run_at) WHERE enabled;

CREATE TABLE tasks_jira.project_links (
    workspace_id     uuid        NOT NULL REFERENCES iam.workspaces (id),
    connection_id    uuid        NOT NULL,
    project_id       uuid        NOT NULL,
    jira_project_key text        NOT NULL,
    created_at       timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, project_id),
    FOREIGN KEY (workspace_id, connection_id) REFERENCES tasks_jira.connections (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id)
);

CREATE TABLE tasks_jira.links (
    id            uuid PRIMARY KEY,
    workspace_id  uuid        NOT NULL REFERENCES iam.workspaces (id),
    connection_id uuid        NOT NULL,
    jira_id       text        NOT NULL CHECK (length(jira_id) BETWEEN 1 AND 40),
    jira_key      text        NOT NULL CHECK (length(jira_key) BETWEEN 1 AND 64),
    item_id       uuid        NOT NULL,
    jira_updated  timestamptz NOT NULL,
    base          jsonb       NOT NULL DEFAULT '{}',
    synced_at     timestamptz NOT NULL,
    UNIQUE (workspace_id, connection_id, jira_id),
    UNIQUE (workspace_id, item_id),
    FOREIGN KEY (workspace_id, connection_id) REFERENCES tasks_jira.connections (workspace_id, id),
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id)
);

CREATE TABLE tasks_jira.sync_runs (
    id            uuid PRIMARY KEY,
    workspace_id  uuid        NOT NULL REFERENCES iam.workspaces (id),
    connection_id uuid        NOT NULL,
    trigger       text        NOT NULL CHECK (trigger IN ('schedule', 'manual')),
    status        text        NOT NULL CHECK (status IN ('running', 'succeeded', 'partial', 'failed')),
    created       integer     NOT NULL DEFAULT 0,
    updated       integer     NOT NULL DEFAULT 0,
    unchanged     integer     NOT NULL DEFAULT 0,
    failed        integer     NOT NULL DEFAULT 0,
    error         text        NOT NULL DEFAULT '',
    started_at    timestamptz NOT NULL,
    finished_at   timestamptz,
    FOREIGN KEY (workspace_id, connection_id) REFERENCES tasks_jira.connections (workspace_id, id)
);
CREATE INDEX sync_runs_connection ON tasks_jira.sync_runs (workspace_id, connection_id, started_at DESC);
