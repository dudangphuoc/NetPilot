-- Project workflows (C-63, plan 11 D18–D19): one automation per (project, trigger). action is {"set_field": field_id, "option_id": id};
-- option_id is a field option (status, single select) or a sprint of an iteration field. Runs synchronously inside ItemWriter.
CREATE TABLE tasks.project_workflows (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid        NOT NULL,
    trigger      text        NOT NULL CHECK (trigger IN ('item_added', 'item_reopened', 'item_closed', 'pr_linked', 'pr_merged',
                                                         'review_approved', 'changes_requested')),
    action       jsonb       NOT NULL,
    enabled      boolean     NOT NULL DEFAULT true,
    updated_at   timestamptz NOT NULL,
    UNIQUE (project_id, trigger),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id) ON DELETE CASCADE
);
CREATE INDEX project_workflows_workspace ON tasks.project_workflows (workspace_id, project_id);
