-- Saved project views (C-63, plan 11 D16–D17): table, board and roadmap over the same items. config is the C# ViewConfig record
-- (filter in GitHub field:value syntax, sort, group_by, column_field, visible_fields, start_field, target_field, zoom).
CREATE TABLE tasks.project_views (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid        NOT NULL,
    name         text        NOT NULL CHECK (length(name) BETWEEN 1 AND 80),
    layout       text        NOT NULL CHECK (layout IN ('table', 'board', 'roadmap')),
    position     integer     NOT NULL DEFAULT 0,
    config       jsonb       NOT NULL DEFAULT '{}',
    created_by   uuid REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id) ON DELETE CASCADE
);
CREATE INDEX project_views_project ON tasks.project_views (workspace_id, project_id, position);
