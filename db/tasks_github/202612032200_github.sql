-- Tasks.GitHub (C-57, W5): one GitHub App per instance (Q15), workspaces bind an installation and repos, pull requests are
-- linked to tasks (many to many), reviews come from GitHub or from the site (MCP/Chat, D21), merges are recorded once per PR
-- whether they ran from the site (user token of the person who clicked, Q16a) or on GitHub. Secrets are sealed with SecretBox (D11).
-- Webhook deliveries are queued as received and applied by the worker; open PRs are reconciled every 5 minutes (Q3b).
CREATE SCHEMA tasks_github;

CREATE TABLE tasks_github.app_settings (
    id             smallint PRIMARY KEY CHECK (id = 1),
    private_key    bytea       NOT NULL,
    webhook_secret bytea       NOT NULL,
    client_secret  bytea,
    key_version    integer     NOT NULL,
    updated_by     uuid REFERENCES iam.users (id),
    updated_at     timestamptz NOT NULL
);

CREATE TABLE tasks_github.installations (
    workspace_id    uuid        NOT NULL REFERENCES iam.workspaces (id),
    installation_id bigint      NOT NULL,
    account_login   text        NOT NULL CHECK (length(account_login) BETWEEN 1 AND 100),
    created_by      uuid REFERENCES iam.users (id),
    created_at      timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, installation_id)
);
CREATE INDEX installations_id ON tasks_github.installations (installation_id);

CREATE TABLE tasks_github.repos (
    id              uuid PRIMARY KEY,
    workspace_id    uuid        NOT NULL REFERENCES iam.workspaces (id),
    installation_id bigint      NOT NULL,
    owner           text        NOT NULL CHECK (length(owner) BETWEEN 1 AND 100),
    name            text        NOT NULL CHECK (length(name) BETWEEN 1 AND 100),
    allowed_methods text[]      NOT NULL DEFAULT '{}',
    next_sync_at    timestamptz NOT NULL,
    locked_at       timestamptz,
    lease_id        uuid,
    created_at      timestamptz NOT NULL,
    updated_at      timestamptz NOT NULL,
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, installation_id) REFERENCES tasks_github.installations (workspace_id, installation_id)
);
CREATE UNIQUE INDEX repos_name ON tasks_github.repos (workspace_id, lower(owner), lower(name));
CREATE INDEX repos_installation ON tasks_github.repos (installation_id, lower(owner), lower(name));
CREATE INDEX repos_due ON tasks_github.repos (next_sync_at);

CREATE TABLE tasks_github.pull_requests (
    id                uuid PRIMARY KEY,
    workspace_id      uuid        NOT NULL REFERENCES iam.workspaces (id),
    repo_id           uuid        NOT NULL,
    number            integer     NOT NULL CHECK (number > 0),
    title             text        NOT NULL,
    body              text        NOT NULL DEFAULT '',
    head_ref          text        NOT NULL,
    base_ref          text        NOT NULL,
    head_sha          text        NOT NULL,
    state             text        NOT NULL CHECK (state IN ('open', 'closed', 'merged')),
    draft             boolean     NOT NULL DEFAULT false,
    mergeable         boolean,
    checks            text        NOT NULL DEFAULT 'none' CHECK (checks IN ('none', 'pending', 'success', 'failure')),
    author_login      text        NOT NULL,
    url               text        NOT NULL,
    github_updated_at timestamptz NOT NULL,
    merged_at         timestamptz,
    closed_at         timestamptz,
    synced_at         timestamptz NOT NULL,
    UNIQUE (workspace_id, repo_id, number),
    UNIQUE (workspace_id, id),
    FOREIGN KEY (workspace_id, repo_id) REFERENCES tasks_github.repos (workspace_id, id)
);
CREATE INDEX pull_requests_open ON tasks_github.pull_requests (workspace_id, repo_id) WHERE state = 'open';
CREATE INDEX pull_requests_merged ON tasks_github.pull_requests (workspace_id, merged_at) WHERE merged_at IS NOT NULL;
CREATE INDEX pull_requests_head ON tasks_github.pull_requests (workspace_id, head_sha);

-- unlinked_at keeps a removed link so the automatic linker does not add it back; a manual link clears it.
CREATE TABLE tasks_github.item_prs (
    workspace_id   uuid        NOT NULL REFERENCES iam.workspaces (id),
    item_id        uuid        NOT NULL,
    pr_id          uuid        NOT NULL,
    linked_by      text        NOT NULL CHECK (linked_by IN ('auto', 'manual')),
    linked_by_user uuid REFERENCES iam.users (id),
    unlinked_at    timestamptz,
    created_at     timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, item_id, pr_id),
    FOREIGN KEY (workspace_id, item_id) REFERENCES tasks.items (workspace_id, id),
    FOREIGN KEY (workspace_id, pr_id) REFERENCES tasks_github.pull_requests (workspace_id, id)
);
CREATE INDEX item_prs_pr ON tasks_github.item_prs (workspace_id, pr_id);

-- author: GitHub login (source github) or MCP client name (source site, D21) with author_user_id = owner of the key.
CREATE TABLE tasks_github.reviews (
    id               uuid PRIMARY KEY,
    workspace_id     uuid        NOT NULL REFERENCES iam.workspaces (id),
    pr_id            uuid        NOT NULL,
    source           text        NOT NULL CHECK (source IN ('github', 'site')),
    author           text        NOT NULL CHECK (length(author) BETWEEN 1 AND 100),
    author_user_id   uuid REFERENCES iam.users (id),
    verdict          text        NOT NULL CHECK (verdict IN ('approve', 'changes', 'comment')),
    body             text        NOT NULL CHECK (length(body) <= 100000),
    findings         jsonb       NOT NULL DEFAULT '[]',
    head_sha         text,
    github_review_id bigint,
    submitted_at     timestamptz NOT NULL,
    created_at       timestamptz NOT NULL,
    FOREIGN KEY (workspace_id, pr_id) REFERENCES tasks_github.pull_requests (workspace_id, id)
);
CREATE INDEX reviews_pr ON tasks_github.reviews (workspace_id, pr_id, submitted_at);
CREATE UNIQUE INDEX reviews_github ON tasks_github.reviews (workspace_id, github_review_id) WHERE github_review_id IS NOT NULL;

CREATE TABLE tasks_github.merges (
    id              uuid PRIMARY KEY,
    workspace_id    uuid        NOT NULL REFERENCES iam.workspaces (id),
    pr_id           uuid        NOT NULL,
    method          text CHECK (method IS NULL OR method IN ('merge', 'squash', 'rebase')),
    merge_sha       text,
    head_sha        text        NOT NULL,
    via             text        NOT NULL CHECK (via IN ('site', 'github')),
    merged_by_user  uuid REFERENCES iam.users (id),
    merged_by_login text        NOT NULL,
    merged_at       timestamptz NOT NULL,
    UNIQUE (workspace_id, pr_id),
    FOREIGN KEY (workspace_id, pr_id) REFERENCES tasks_github.pull_requests (workspace_id, id)
);
CREATE INDEX merges_at ON tasks_github.merges (workspace_id, merged_at);

CREATE TABLE tasks_github.user_tokens (
    user_id     uuid PRIMARY KEY REFERENCES iam.users (id),
    login       text        NOT NULL,
    tokens      bytea       NOT NULL,
    key_version integer     NOT NULL,
    updated_at  timestamptz NOT NULL
);

CREATE TABLE tasks_github.user_logins (
    id               uuid PRIMARY KEY,
    user_id          uuid        NOT NULL REFERENCES iam.users (id),
    device_code      bytea       NOT NULL,
    key_version      integer     NOT NULL,
    interval_seconds integer     NOT NULL,
    next_poll_at     timestamptz NOT NULL,
    expires_at       timestamptz NOT NULL,
    created_at       timestamptz NOT NULL
);
CREATE INDEX user_logins_user ON tasks_github.user_logins (user_id);

CREATE TABLE tasks_github.deliveries (
    id           uuid PRIMARY KEY,
    delivery_id  text        NOT NULL UNIQUE,
    event        text        NOT NULL,
    payload      jsonb       NOT NULL,
    received_at  timestamptz NOT NULL,
    attempts     integer     NOT NULL DEFAULT 0,
    next_at      timestamptz NOT NULL,
    locked_at    timestamptz,
    lease_id     uuid,
    processed_at timestamptz,
    error        text
);
CREATE INDEX deliveries_pending ON tasks_github.deliveries (next_at) WHERE processed_at IS NULL;
CREATE INDEX deliveries_processed ON tasks_github.deliveries (processed_at) WHERE processed_at IS NOT NULL;

CREATE TABLE tasks_github.sync_runs (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    repo_id      uuid        NOT NULL,
    status       text        NOT NULL CHECK (status IN ('running', 'succeeded', 'failed')),
    prs          integer     NOT NULL DEFAULT 0,
    error        text,
    started_at   timestamptz NOT NULL,
    finished_at  timestamptz,
    FOREIGN KEY (workspace_id, repo_id) REFERENCES tasks_github.repos (workspace_id, id)
);
CREATE INDEX sync_runs_repo ON tasks_github.sync_runs (workspace_id, repo_id, started_at DESC);
