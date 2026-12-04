-- Workflow editor (C-63): allowed status moves of a project, by status option. No row for a project = any status to any status.
-- Enforced in ItemWriter on site writes only (sync sources and workflow rules move freely). Adds the jira_status_changed trigger.
CREATE TABLE tasks.status_transitions (
    workspace_id   uuid NOT NULL REFERENCES iam.workspaces (id),
    project_id     uuid NOT NULL,
    from_option_id uuid NOT NULL,
    to_option_id   uuid NOT NULL,
    PRIMARY KEY (project_id, from_option_id, to_option_id),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id) ON DELETE CASCADE,
    FOREIGN KEY (workspace_id, from_option_id) REFERENCES tasks.field_options (workspace_id, id) ON DELETE CASCADE,
    FOREIGN KEY (workspace_id, to_option_id) REFERENCES tasks.field_options (workspace_id, id) ON DELETE CASCADE
);
CREATE INDEX status_transitions_workspace ON tasks.status_transitions (workspace_id, project_id);

ALTER TABLE tasks.project_workflows DROP CONSTRAINT project_workflows_trigger_check;
ALTER TABLE tasks.project_workflows ADD CONSTRAINT project_workflows_trigger_check CHECK (trigger IN ('item_added', 'item_reopened', 'item_closed',
    'pr_linked', 'pr_merged', 'review_approved', 'changes_requested', 'jira_status_changed'));
