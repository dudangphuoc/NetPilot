-- Plan 13 D33/D38: declarative report layouts (every save is a new version) and the period snapshots used for "changes".
CREATE TABLE tasks.report_layouts (
    id            uuid PRIMARY KEY,
    layout_key    text        NOT NULL CHECK (length(layout_key) BETWEEN 1 AND 64),
    version       integer     NOT NULL CHECK (version >= 1),
    project_id    uuid REFERENCES tasks.projects (id) ON DELETE CASCADE,
    owner_user_id uuid REFERENCES iam.users (id) ON DELETE CASCADE,
    name          text        NOT NULL CHECK (length(name) BETWEEN 1 AND 200),
    body          jsonb       NOT NULL,
    is_template   boolean     NOT NULL DEFAULT false,
    created_by    uuid REFERENCES iam.users (id) ON DELETE SET NULL,
    created_at    timestamptz NOT NULL,
    CHECK ((project_id IS NULL) <> (owner_user_id IS NULL)),
    UNIQUE (layout_key, version)
);
CREATE INDEX report_layouts_project ON tasks.report_layouts (project_id, layout_key, version DESC);
CREATE INDEX report_layouts_owner ON tasks.report_layouts (owner_user_id, layout_key, version DESC);

CREATE TABLE tasks.report_snapshots (
    id            uuid PRIMARY KEY,
    project_id    uuid REFERENCES tasks.projects (id) ON DELETE CASCADE,
    owner_user_id uuid REFERENCES iam.users (id) ON DELETE CASCADE,
    layout_key    text        NOT NULL CHECK (length(layout_key) BETWEEN 1 AND 64),
    period_start  date        NOT NULL,
    period_end    date        NOT NULL,
    data          jsonb       NOT NULL,
    published_at  timestamptz,
    created_at    timestamptz NOT NULL,
    CHECK ((project_id IS NULL) <> (owner_user_id IS NULL)),
    CHECK (period_end >= period_start)
);
CREATE INDEX report_snapshots_project ON tasks.report_snapshots (project_id, period_end DESC);
CREATE INDEX report_snapshots_owner ON tasks.report_snapshots (owner_user_id, period_end DESC);
