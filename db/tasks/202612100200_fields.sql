-- Project fields (C-63, plan 11 D11–D15). Status values live in items.status/status_category and must match an option of the
-- project's status field when written from the site; iteration values live in items.sprint_id; every other value is one row of
-- item_field_values. Sub-issues: items.parent_id in the same project, progress = direct children done / direct children.
CREATE TABLE tasks.project_fields (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid        NOT NULL,
    name         text        NOT NULL CHECK (length(name) BETWEEN 1 AND 80),
    kind         text        NOT NULL CHECK (kind IN ('status', 'iteration', 'number', 'date', 'text', 'single_select', 'sub_issues_progress', 'builtin')),
    position     integer     NOT NULL DEFAULT 0,
    settings     jsonb       NOT NULL DEFAULT '{}',
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX project_fields_name ON tasks.project_fields (project_id, lower(name));
CREATE UNIQUE INDEX project_fields_one_status ON tasks.project_fields (project_id) WHERE kind = 'status';
CREATE UNIQUE INDEX project_fields_one_iteration ON tasks.project_fields (project_id) WHERE kind = 'iteration';

CREATE TABLE tasks.field_options (
    id           uuid PRIMARY KEY,
    workspace_id uuid    NOT NULL REFERENCES iam.workspaces (id),
    field_id     uuid    NOT NULL,
    name         text    NOT NULL CHECK (length(name) BETWEEN 1 AND 60),
    color        text    NOT NULL DEFAULT 'gray' CHECK (length(color) <= 20),
    category     text    CHECK (category IN ('todo', 'in_progress', 'done')),
    position     integer NOT NULL DEFAULT 0,
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, field_id) REFERENCES tasks.project_fields (workspace_id, id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX field_options_name ON tasks.field_options (field_id, lower(name));

CREATE TABLE tasks.item_field_values (
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    item_id      uuid        NOT NULL,
    field_id     uuid        NOT NULL,
    text_value   text CHECK (length(text_value) <= 1000),
    number_value numeric(18, 4),
    date_value   date,
    option_id    uuid,
    updated_at   timestamptz NOT NULL,
    PRIMARY KEY (item_id, field_id),
    CHECK (num_nonnulls(text_value, number_value, date_value, option_id) = 1),
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id) ON DELETE CASCADE,
    FOREIGN KEY (workspace_id, field_id) REFERENCES tasks.project_fields (workspace_id, id) ON DELETE CASCADE,
    FOREIGN KEY (workspace_id, option_id) REFERENCES tasks.field_options (workspace_id, id) ON DELETE CASCADE
);
CREATE INDEX item_field_values_field ON tasks.item_field_values (workspace_id, field_id);

ALTER TABLE tasks.sprints
    ADD COLUMN field_id uuid,
    ADD COLUMN duration_days integer NOT NULL DEFAULT 14 CHECK (duration_days BETWEEN 1 AND 365),
    ADD CONSTRAINT sprints_field_fk FOREIGN KEY (workspace_id, field_id) REFERENCES tasks.project_fields (workspace_id, id) ON DELETE SET NULL (field_id);

ALTER TABLE tasks.items ADD COLUMN parent_id uuid;
ALTER TABLE tasks.items ADD CONSTRAINT items_parent_fk FOREIGN KEY (workspace_id, parent_id) REFERENCES tasks.items (workspace_id, id) ON DELETE SET NULL (parent_id);
ALTER TABLE tasks.items ADD CONSTRAINT items_parent_not_self CHECK (parent_id IS NULL OR parent_id <> id);
CREATE INDEX items_parent ON tasks.items (workspace_id, parent_id) WHERE parent_id IS NOT NULL;
