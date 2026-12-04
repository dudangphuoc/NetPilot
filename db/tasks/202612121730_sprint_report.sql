-- Sprint report (plan 13 W9): a sprint goal, a per-task "why not released" note and saved report templates.
-- report_templates.config is opaque JSON owned by the web editor (sections, columns, filters); kind picks the built-in it started from.
ALTER TABLE tasks.sprints ADD COLUMN goal text NOT NULL DEFAULT '' CHECK (length(goal) <= 2000);

CREATE TABLE tasks.item_release_notes (
    workspace_id uuid        NOT NULL,
    item_id      uuid        NOT NULL,
    note         text        NOT NULL CHECK (length(note) <= 2000),
    updated_by   uuid REFERENCES iam.users (id),
    updated_at   timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, item_id),
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id) ON DELETE CASCADE
);

CREATE TABLE tasks.report_templates (
    id            uuid PRIMARY KEY,
    owner_user_id uuid        NOT NULL REFERENCES iam.users (id) ON DELETE CASCADE,
    kind          text        NOT NULL CHECK (kind IN ('sprint', 'weekly', 'release_notes')),
    name          text        NOT NULL CHECK (length(name) BETWEEN 1 AND 120),
    config        jsonb       NOT NULL CHECK (length(config::text) <= 20000),
    created_at    timestamptz NOT NULL,
    updated_at    timestamptz NOT NULL
);
CREATE INDEX report_templates_owner ON tasks.report_templates (owner_user_id, updated_at DESC);
