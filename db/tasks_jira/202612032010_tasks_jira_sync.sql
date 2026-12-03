-- Jira two-way sync (C-57 W3). outbox: one row per Copilot item with local changes to push (fields merged, version bumped on
-- every new change so a push that raced a newer edit keeps the row). inbox: one row per Jira issue named by a signed webhook;
-- the worker re-reads the issue from Jira instead of trusting the payload. links.conflict holds fields both sides changed
-- under the manual policy: {"<field>": {"base": …, "local": …, "remote": …}}; nothing is overwritten until someone resolves.
ALTER TABLE tasks_jira.connections ADD COLUMN webhook_secret bytea;
ALTER TABLE tasks_jira.connections ADD COLUMN webhook_key_version integer;

ALTER TABLE tasks_jira.links ADD COLUMN conflict jsonb;
CREATE INDEX links_conflict ON tasks_jira.links (workspace_id) WHERE conflict IS NOT NULL;

CREATE TABLE tasks_jira.outbox (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    item_id      uuid        NOT NULL,
    fields       jsonb       NOT NULL DEFAULT '[]',
    version      integer     NOT NULL DEFAULT 1,
    attempts     integer     NOT NULL DEFAULT 0,
    next_at      timestamptz NOT NULL,
    locked_at    timestamptz,
    lease_id     uuid,
    last_error   text        NOT NULL DEFAULT '',
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, item_id),
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id)
);
CREATE INDEX outbox_due ON tasks_jira.outbox (next_at);

CREATE TABLE tasks_jira.inbox (
    id            uuid PRIMARY KEY,
    workspace_id  uuid        NOT NULL REFERENCES iam.workspaces (id),
    connection_id uuid        NOT NULL,
    jira_id       text        NOT NULL CHECK (length(jira_id) BETWEEN 1 AND 40),
    event         text        NOT NULL CHECK (length(event) BETWEEN 1 AND 60),
    received_at   timestamptz NOT NULL,
    attempts      integer     NOT NULL DEFAULT 0,
    next_at       timestamptz NOT NULL,
    locked_at     timestamptz,
    lease_id      uuid,
    last_error    text        NOT NULL DEFAULT '',
    UNIQUE (workspace_id, connection_id, jira_id),
    FOREIGN KEY (workspace_id, connection_id) REFERENCES tasks_jira.connections (workspace_id, id)
);
CREATE INDEX inbox_due ON tasks_jira.inbox (next_at);
