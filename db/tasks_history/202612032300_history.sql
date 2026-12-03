-- History site and releases (C-57, Tasks.History): one timeline of plan, decision and note entries typed by people and
-- of entries the other task features append through ITaskTimelineSink (task.*, pr.*, review.*, merge.*, release.*).
-- Only plan|decision|note entries are editable; every edit keeps the previous body in entry_revisions.
-- A release has at most one draft per (project, version); publishing freezes it as the next revision of that version (D22),
-- the trigger refuses any later UPDATE or DELETE of a published row.
CREATE SCHEMA tasks_history;

CREATE TABLE tasks_history.entries (
    id               uuid PRIMARY KEY,
    workspace_id     uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id       uuid,
    item_id          uuid,
    kind             text        NOT NULL CHECK (kind ~ '^(plan|decision|note|task|pr|review|merge|release)(\.[a-z_]{1,40})?$'),
    ref              jsonb       NOT NULL DEFAULT '{}',
    body             text        NOT NULL CHECK (length(body) BETWEEN 1 AND 100000),
    author_person_id uuid,
    author_user_id   uuid REFERENCES iam.users (id),
    at               timestamptz NOT NULL,
    editable         boolean     NOT NULL,
    revision         integer     NOT NULL DEFAULT 1,
    updated_at       timestamptz NOT NULL,
    search           tsvector GENERATED ALWAYS AS (to_tsvector('simple'::regconfig, kind || ' ' || body)) STORED,
    CHECK (NOT editable OR kind IN ('plan', 'decision', 'note')),
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id),
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id),
    FOREIGN KEY (workspace_id, author_person_id) REFERENCES tasks.people (workspace_id, id)
);
CREATE INDEX entries_workspace ON tasks_history.entries (workspace_id, at DESC, id DESC);
CREATE INDEX entries_project ON tasks_history.entries (workspace_id, project_id, at DESC, id DESC) WHERE project_id IS NOT NULL;
CREATE INDEX entries_item ON tasks_history.entries (workspace_id, item_id, at DESC, id DESC) WHERE item_id IS NOT NULL;
CREATE INDEX entries_search ON tasks_history.entries USING gin (search);

CREATE TABLE tasks_history.entry_revisions (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    entry_id     uuid        NOT NULL,
    revision     integer     NOT NULL,
    body         text        NOT NULL,
    edited_by    uuid REFERENCES iam.users (id),
    edited_at    timestamptz NOT NULL,
    UNIQUE (entry_id, revision),
    FOREIGN KEY (workspace_id, entry_id) REFERENCES tasks_history.entries (workspace_id, id)
);
CREATE INDEX entry_revisions_entry ON tasks_history.entry_revisions (workspace_id, entry_id, revision DESC);

CREATE TABLE tasks_history.releases (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid,
    version      text        NOT NULL CHECK (length(version) BETWEEN 1 AND 64 AND version !~ '\s'),
    revision     integer     NOT NULL DEFAULT 0 CHECK (revision >= 0),
    status       text        NOT NULL CHECK (status IN ('draft', 'published')),
    title        text        NOT NULL CHECK (length(title) BETWEEN 1 AND 300),
    body         text        NOT NULL CHECK (length(body) <= 200000),
    pr_refs      jsonb       NOT NULL DEFAULT '[]',
    item_refs    jsonb       NOT NULL DEFAULT '[]',
    manual_notes text        NOT NULL DEFAULT '' CHECK (length(manual_notes) <= 50000),
    range_from   timestamptz,
    range_to     timestamptz NOT NULL,
    created_by   uuid REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    published_by uuid REFERENCES iam.users (id),
    published_at timestamptz,
    CHECK ((status = 'published') = (published_at IS NOT NULL AND revision > 0)),
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id)
);
CREATE UNIQUE INDEX releases_published ON tasks_history.releases (workspace_id, project_id, version, revision) NULLS NOT DISTINCT
    WHERE status = 'published';
CREATE UNIQUE INDEX releases_one_draft ON tasks_history.releases (workspace_id, project_id, version) NULLS NOT DISTINCT
    WHERE status = 'draft';
CREATE INDEX releases_workspace ON tasks_history.releases (workspace_id, updated_at DESC, id DESC);

CREATE FUNCTION tasks_history.releases_frozen() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF OLD.status = 'published' THEN
        RAISE EXCEPTION 'published release % is immutable', OLD.id USING ERRCODE = 'check_violation';
    END IF;
    RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
END $$;
CREATE TRIGGER releases_frozen BEFORE UPDATE OR DELETE ON tasks_history.releases
    FOR EACH ROW EXECUTE FUNCTION tasks_history.releases_frozen();
