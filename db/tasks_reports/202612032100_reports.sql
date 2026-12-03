-- Task reports (C-57, W4): a DOCX template is cut by the sandbox into sections (header, footer, block, table, signature);
-- every edit of a section inserts a new version, older versions are never updated. An export renders the latest
-- versions with TemplateRenderer, the sandbox turns the HTML into PDF and the file lands in files.files.
CREATE SCHEMA tasks_reports;

CREATE TABLE tasks_reports.templates (
    id             uuid PRIMARY KEY,
    workspace_id   uuid        NOT NULL REFERENCES iam.workspaces (id),
    name           text        NOT NULL CHECK (length(name) BETWEEN 1 AND 200),
    source_file_id uuid,
    css            text        NOT NULL DEFAULT '' CHECK (length(css) <= 100000),
    created_by     uuid REFERENCES iam.users (id),
    created_at     timestamptz NOT NULL,
    updated_at     timestamptz NOT NULL,
    UNIQUE (workspace_id, id)
);
CREATE INDEX templates_workspace ON tasks_reports.templates (workspace_id, created_at DESC);

CREATE TABLE tasks_reports.template_sections (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    template_id  uuid        NOT NULL,
    section_key  text        NOT NULL CHECK (section_key ~ '^s[0-9]{1,4}$'),
    version      integer     NOT NULL CHECK (version >= 1),
    position     integer     NOT NULL CHECK (position >= 0),
    kind         text        NOT NULL CHECK (kind IN ('header', 'footer', 'block', 'table', 'signature')),
    title        text        NOT NULL CHECK (length(title) BETWEEN 1 AND 200),
    html         text        NOT NULL CHECK (length(html) <= 200000),
    created_by   uuid REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, template_id, section_key, version),
    FOREIGN KEY (workspace_id, template_id) REFERENCES tasks_reports.templates (workspace_id, id)
);

CREATE FUNCTION tasks_reports.sections_immutable() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'tasks_reports.template_sections rows are immutable; insert a new version';
END $$;
CREATE TRIGGER template_sections_immutable BEFORE UPDATE ON tasks_reports.template_sections
    FOR EACH ROW EXECUTE FUNCTION tasks_reports.sections_immutable();

CREATE TABLE tasks_reports.exports (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    template_id  uuid        NOT NULL,
    item_ids     uuid[]      NOT NULL,
    format       text        NOT NULL CHECK (format IN ('pdf')),
    file_id      uuid        NOT NULL,
    file_name    text        NOT NULL,
    created_by   uuid REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    FOREIGN KEY (workspace_id, template_id) REFERENCES tasks_reports.templates (workspace_id, id)
);
CREATE INDEX exports_workspace ON tasks_reports.exports (workspace_id, created_at DESC);
CREATE INDEX exports_template ON tasks_reports.exports (workspace_id, template_id, created_at DESC);
