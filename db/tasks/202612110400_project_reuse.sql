-- Project reuse (plan 13 D41–D44): user templates point at a source project; duplicates remember their source.
-- tasks.projects.template gains weekly_delivery; the inline CHECK of 202612100110 is named projects_template_check by Postgres.
CREATE TABLE tasks.user_project_templates (
    id                uuid PRIMARY KEY,
    owner_user_id     uuid        NOT NULL REFERENCES iam.users (id),
    name              text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 80),
    source_project_id uuid        NOT NULL REFERENCES tasks.projects (id) ON DELETE CASCADE,
    created_at        timestamptz NOT NULL
);
CREATE INDEX user_project_templates_owner ON tasks.user_project_templates (owner_user_id, created_at DESC);
CREATE INDEX user_project_templates_source ON tasks.user_project_templates (source_project_id);

ALTER TABLE tasks.projects DROP CONSTRAINT projects_template_check;
ALTER TABLE tasks.projects ADD CONSTRAINT projects_template_check
    CHECK (template IN ('none', 'team_planning', 'kanban', 'feature_release', 'bug_tracker', 'blank_table', 'blank_board', 'blank_roadmap',
                        'weekly_delivery'));

ALTER TABLE tasks.projects ADD COLUMN source_project_id uuid REFERENCES tasks.projects (id) ON DELETE SET NULL;
