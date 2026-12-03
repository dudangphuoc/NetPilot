-- Task detail (plan 13 D53, D54). Attachments point at files.files of the project workspace and are soft-deleted; inline = shown in the
-- description body. Comments become editable (edited_at), soft-deletable (deleted_at) and remember the Jira "updated" stamp
-- (external_updated_at) so a resync only rewrites a body Jira changed.
CREATE TABLE tasks.item_attachments (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    item_id      uuid        NOT NULL,
    file_id      uuid        NOT NULL REFERENCES files.files (id),
    name         text        NOT NULL CHECK (length(name) BETWEEN 1 AND 255),
    media_type   text        NOT NULL,
    size_bytes   integer     NOT NULL CHECK (size_bytes BETWEEN 0 AND 10485760),
    inline       boolean     NOT NULL DEFAULT false,
    created_by   uuid        REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    deleted_at   timestamptz,
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id)
);
CREATE INDEX item_attachments_item ON tasks.item_attachments (workspace_id, item_id, created_at);
CREATE INDEX item_attachments_file ON tasks.item_attachments (file_id) WHERE deleted_at IS NULL;

ALTER TABLE tasks.item_comments
    ADD COLUMN edited_at timestamptz,
    ADD COLUMN deleted_at timestamptz,
    ADD COLUMN external_updated_at timestamptz;
ALTER TABLE tasks.item_comments ADD COLUMN author_user_id uuid REFERENCES iam.users (id);
