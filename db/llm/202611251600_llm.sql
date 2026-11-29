-- Providers (H03, C-18 BYOK, C-21): connections with an owner (instance / workspace / user), encrypted keys,
-- models per connection (tier, state limit for decision models), workspace BYOK policy, usage per minute.
CREATE SCHEMA llm;

CREATE TABLE llm.connections (
    id            uuid PRIMARY KEY,
    owner_kind    text        NOT NULL CHECK (owner_kind IN ('instance', 'workspace', 'user')),
    workspace_id  uuid        REFERENCES iam.workspaces (id),
    user_id       uuid        REFERENCES iam.users (id),
    name          text        NOT NULL,
    protocol      text        NOT NULL CHECK (protocol IN ('chat', 'decision')),
    provider_type text        NOT NULL CHECK (provider_type IN ('open_ai_compatible', 'anthropic', 'type_safe')),
    endpoint      text        NOT NULL,
    secret        bytea       NOT NULL,
    key_version   int         NOT NULL,
    key_hint      text        NOT NULL,
    default_model text        NOT NULL,
    created_by    uuid        REFERENCES iam.users (id),
    created_at    timestamptz NOT NULL,
    rotated_at    timestamptz NOT NULL,
    deleted_at    timestamptz,
    CHECK ((owner_kind = 'instance' AND workspace_id IS NULL AND user_id IS NULL)
        OR (owner_kind = 'workspace' AND workspace_id IS NOT NULL AND user_id IS NULL)
        OR (owner_kind = 'user' AND workspace_id IS NULL AND user_id IS NOT NULL))
);
CREATE INDEX connections_owner ON llm.connections (owner_kind, workspace_id, user_id) WHERE deleted_at IS NULL;

CREATE TABLE llm.models (
    connection_id    uuid    NOT NULL REFERENCES llm.connections (id),
    model            text    NOT NULL,
    tier             text    NOT NULL CHECK (tier IN ('cheap', 'standard', 'reasoning', 'decision')),
    max_state_tokens int,
    rpm_limit        int,
    available        boolean NOT NULL DEFAULT true,
    PRIMARY KEY (connection_id, model)
);

CREATE TABLE llm.byok_policy (
    workspace_id            uuid PRIMARY KEY REFERENCES iam.workspaces (id),
    allow_user_keys         boolean     NOT NULL,
    allow_instance_fallback boolean     NOT NULL,
    updated_at              timestamptz NOT NULL
);

CREATE TABLE llm.usage (
    minute        timestamptz NOT NULL,
    connection_id uuid        NOT NULL REFERENCES llm.connections (id),
    requests      int         NOT NULL,
    errors        int         NOT NULL,
    input_tokens  bigint      NOT NULL,
    output_tokens bigint      NOT NULL,
    PRIMARY KEY (connection_id, minute)
);
