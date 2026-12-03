-- Global GitHub connections (plan 13 D12–D16): a GitHub App (kind app) or a personal access token (kind token) entered once per
-- instance, secrets sealed with SecretBox for owner = GlobalIntegrations.OwnerId. A project binds one global connection
-- (project_bindings), then picks installations and repos from it. Sign-ins through an App are kept per global connection and user.
-- workspace_apps, workspace_settings, workspace_user_tokens and app_settings are frozen (only the start-up migrator reads them).
CREATE TABLE tasks_github.global_connections (
    id             uuid PRIMARY KEY,
    name           text        NOT NULL UNIQUE CHECK (length(name) BETWEEN 1 AND 100),
    kind           text        NOT NULL CHECK (kind IN ('app', 'token')),
    app_id         text CHECK (app_id IS NULL OR length(app_id) BETWEEN 1 AND 40),
    client_id      text CHECK (client_id IS NULL OR length(client_id) BETWEEN 1 AND 100),
    private_key    bytea,
    client_secret  bytea,
    token          bytea,
    token_login    text CHECK (token_login IS NULL OR length(token_login) BETWEEN 1 AND 100),
    webhook_secret bytea       NOT NULL,
    key_version    integer     NOT NULL,
    updated_by     uuid REFERENCES iam.users (id),
    updated_at     timestamptz NOT NULL,
    CHECK (kind = 'token' OR (app_id IS NOT NULL AND client_id IS NOT NULL AND private_key IS NOT NULL)),
    CHECK (kind = 'app' OR (token IS NOT NULL AND token_login IS NOT NULL))
);

CREATE TABLE tasks_github.user_connection_tokens (
    global_connection_id uuid        NOT NULL REFERENCES tasks_github.global_connections (id) ON DELETE CASCADE,
    user_id              uuid        NOT NULL REFERENCES iam.users (id),
    login                text        NOT NULL,
    tokens               bytea       NOT NULL,
    key_version          integer     NOT NULL,
    updated_at           timestamptz NOT NULL,
    PRIMARY KEY (global_connection_id, user_id)
);

CREATE TABLE tasks_github.project_bindings (
    workspace_id         uuid PRIMARY KEY REFERENCES iam.workspaces (id),
    global_connection_id uuid        NOT NULL REFERENCES tasks_github.global_connections (id),
    updated_by           uuid REFERENCES iam.users (id),
    updated_at           timestamptz NOT NULL
);
CREATE INDEX project_bindings_global ON tasks_github.project_bindings (global_connection_id);

ALTER TABLE tasks_github.installations ADD COLUMN global_connection_id uuid REFERENCES tasks_github.global_connections (id);

-- A delivery on /api/webhooks/github/global/<id> is signed with that connection's secret and fans out to every workspace bound to it.
ALTER TABLE tasks_github.deliveries ADD COLUMN global_connection_id uuid REFERENCES tasks_github.global_connections (id);
