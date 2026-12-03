-- Tasks.GitHub modes (D32, D33, W10c).
-- The instance GitHub App keeps its private key, webhook secret and client secret in app_settings and now also its App ID and
-- Client ID, entered in Admin instead of server configuration. Existing rows get NULL: the App counts as not configured until an
-- instance administrator saves App ID and Client ID once.
ALTER TABLE tasks_github.app_settings ADD COLUMN app_id text CHECK (app_id IS NULL OR length(app_id) BETWEEN 1 AND 40);
ALTER TABLE tasks_github.app_settings ADD COLUMN client_id text CHECK (client_id IS NULL OR length(client_id) BETWEEN 1 AND 100);

-- Each workspace picks how it reaches GitHub. No row means mode 'app' (the behaviour before W10c). Mode 'token' uses a personal access
-- token of the workspace for reads, reviews and merges (merges run as the token owner), and its own webhook secret for repo webhooks
-- sent to /hooks/github?workspace=<id>. token and webhook_secret are sealed with SecretBox for owner = workspace_id and never returned.
CREATE TABLE tasks_github.workspace_settings (
    workspace_id   uuid PRIMARY KEY REFERENCES iam.workspaces (id),
    mode           text        NOT NULL CHECK (mode IN ('app', 'token')),
    token          bytea,
    token_login    text CHECK (token_login IS NULL OR length(token_login) BETWEEN 1 AND 100),
    webhook_secret bytea,
    key_version    integer     NOT NULL,
    updated_by     uuid REFERENCES iam.users (id),
    updated_at     timestamptz NOT NULL,
    CHECK (mode = 'app' OR (token IS NOT NULL AND token_login IS NOT NULL AND webhook_secret IS NOT NULL))
);

-- A repo bound in token mode has no installation. Existing rows keep theirs.
ALTER TABLE tasks_github.repos ALTER COLUMN installation_id DROP NOT NULL;

-- A delivery signed with a workspace webhook secret (token mode) applies to that workspace only. Existing rows are App deliveries: NULL.
ALTER TABLE tasks_github.deliveries ADD COLUMN workspace_id uuid REFERENCES iam.workspaces (id);
