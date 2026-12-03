-- Tasks.GitHub per project (plan 11 D23, W7). The GitHub App moves from the instance (app_settings, no longer read) to each workspace,
-- in practice the hidden workspace of a project. Secrets are sealed with SecretBox for owner = workspace_id and never returned. App
-- webhooks arrive on /api/webhooks/github/app/<workspace_id> and are checked against that workspace's webhook_secret only.
CREATE TABLE tasks_github.workspace_apps (
    workspace_id   uuid PRIMARY KEY REFERENCES iam.workspaces (id),
    app_id         text        NOT NULL CHECK (length(app_id) BETWEEN 1 AND 40),
    client_id      text        NOT NULL CHECK (length(client_id) BETWEEN 1 AND 100),
    private_key    bytea       NOT NULL,
    webhook_secret bytea       NOT NULL,
    client_secret  bytea,
    key_version    integer     NOT NULL,
    updated_by     uuid REFERENCES iam.users (id),
    updated_at     timestamptz NOT NULL
);

-- A GitHub sign-in (device flow) is issued by the App of one workspace, so the user token and its refresh belong to that workspace.
-- user_tokens (one per user, instance App) is no longer read. Existing sign-ins in progress have no workspace and count as expired.
CREATE TABLE tasks_github.workspace_user_tokens (
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    user_id      uuid        NOT NULL REFERENCES iam.users (id),
    login        text        NOT NULL,
    tokens       bytea       NOT NULL,
    key_version  integer     NOT NULL,
    updated_at   timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, user_id)
);

ALTER TABLE tasks_github.user_logins ADD COLUMN workspace_id uuid REFERENCES iam.workspaces (id);
