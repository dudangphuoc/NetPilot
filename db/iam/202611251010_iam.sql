-- Identity (H01): users, workspaces, members, API keys (cpk_), embed keys (cpe_). Tokens are stored as HMAC hashes.
CREATE SCHEMA iam;

CREATE TABLE iam.users (
    id                uuid PRIMARY KEY,
    email             text        NOT NULL,
    name              text        NOT NULL,
    is_instance_admin boolean     NOT NULL DEFAULT false,
    created_at        timestamptz NOT NULL,
    disabled_at       timestamptz
);
CREATE UNIQUE INDEX users_email ON iam.users (lower(email));

CREATE TABLE iam.workspaces (
    id         uuid PRIMARY KEY,
    slug       text        NOT NULL UNIQUE,
    name       text        NOT NULL,
    created_at timestamptz NOT NULL,
    deleted_at timestamptz
);

CREATE TABLE iam.members (
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    user_id      uuid        NOT NULL REFERENCES iam.users (id),
    role         text        NOT NULL,
    created_at   timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, user_id)
);

CREATE TABLE iam.api_keys (
    id           uuid PRIMARY KEY,
    user_id      uuid        NOT NULL REFERENCES iam.users (id),
    workspace_id uuid        REFERENCES iam.workspaces (id),
    name         text        NOT NULL,
    token_hash   text        NOT NULL UNIQUE,
    hint         text        NOT NULL,
    created_at   timestamptz NOT NULL,
    last_used_at timestamptz,
    revoked_at   timestamptz
);

CREATE TABLE iam.embed_keys (
    id              uuid PRIMARY KEY,
    workspace_id    uuid        NOT NULL REFERENCES iam.workspaces (id),
    agent           text        NOT NULL,
    name            text        NOT NULL,
    token_hash      text        NOT NULL UNIQUE,
    hint            text        NOT NULL,
    allowed_origins text[]      NOT NULL,
    rate_per_minute int         NOT NULL,
    created_by      uuid        NOT NULL REFERENCES iam.users (id),
    created_at      timestamptz NOT NULL,
    revoked_at      timestamptz
);
