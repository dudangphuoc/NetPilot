-- Task sprints (C-57, D30): created on the site only, never imported from Jira. project_id null = the whole workspace.
-- A task belongs to at most one sprint (items.sprint_id); null = backlog. A closed sprint keeps its tasks and accepts no new ones.
CREATE TABLE tasks.sprints (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid,
    name         text        NOT NULL CHECK (length(name) BETWEEN 1 AND 120),
    starts_on    date        NOT NULL,
    ends_on      date        NOT NULL,
    state        text        NOT NULL DEFAULT 'planned' CHECK (state IN ('planned', 'active', 'closed')),
    closed_at    timestamptz,
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    CHECK (ends_on >= starts_on),
    CHECK ((state = 'closed') = (closed_at IS NOT NULL)),
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id)
);
CREATE INDEX sprints_workspace ON tasks.sprints (workspace_id, starts_on DESC, id DESC);

ALTER TABLE tasks.items ADD COLUMN sprint_id uuid;
ALTER TABLE tasks.items ADD CONSTRAINT items_sprint_fk FOREIGN KEY (workspace_id, sprint_id) REFERENCES tasks.sprints (workspace_id, id);
CREATE INDEX items_sprint ON tasks.items (workspace_id, sprint_id, id DESC) WHERE sprint_id IS NOT NULL;
