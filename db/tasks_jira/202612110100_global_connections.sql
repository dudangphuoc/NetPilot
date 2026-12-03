-- Global Jira connections (plan 13 D12–D16). Credentials (site, service account, API token, webhook secret) live once per instance and
-- are sealed with SecretBox for owner = GlobalIntegrations.OwnerId. A project keeps its sync settings in tasks_jira.connections and only
-- points at a global connection; the credential columns of tasks_jira.connections are frozen (no longer read) until a later cleanup.
CREATE TABLE tasks_jira.global_connections (
    id             uuid PRIMARY KEY,
    name           text        NOT NULL UNIQUE CHECK (length(name) BETWEEN 1 AND 100),
    base_url       text        NOT NULL CHECK (length(base_url) BETWEEN 8 AND 300),
    auth_email     text        NOT NULL CHECK (length(auth_email) BETWEEN 3 AND 254),
    secret         bytea       NOT NULL,
    webhook_secret bytea       NOT NULL,
    key_version    integer     NOT NULL,
    created_by     uuid REFERENCES iam.users (id),
    created_at     timestamptz NOT NULL,
    updated_at     timestamptz NOT NULL
);

ALTER TABLE tasks_jira.connections ADD COLUMN global_connection_id uuid REFERENCES tasks_jira.global_connections (id);
CREATE INDEX connections_global ON tasks_jira.connections (global_connection_id);
CREATE INDEX project_links_key ON tasks_jira.project_links (connection_id, upper(jira_project_key));
