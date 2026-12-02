-- Knowledge stage 2 (C-54): vector stores chosen per workspace, chunk packs (source of truth for moving stores without
-- re-embedding) and quotas. No workspace_stores row = the workspace uses the default store; instance-wide sources always
-- stay in the builtin store. Secrets are sealed with SecretBox bound to the store id (secret_hint = Username@Host or masked key tail).
CREATE TABLE knowledge.stores (
    id           uuid        PRIMARY KEY,
    workspace_id uuid        REFERENCES iam.workspaces (id),
    kind         text        NOT NULL CHECK (kind IN ('builtin', 'pgvector', 'qdrant')),
    name         text        NOT NULL,
    endpoint     text        NOT NULL DEFAULT '',
    collection   text        NOT NULL DEFAULT '',
    secret       bytea,
    key_version  integer,
    secret_hint  text        NOT NULL DEFAULT '',
    is_default   boolean     NOT NULL DEFAULT false,
    created_by   uuid,
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    deleted_at   timestamptz,
    CHECK (NOT is_default OR workspace_id IS NULL)
);
CREATE UNIQUE INDEX stores_one_default ON knowledge.stores ((true)) WHERE is_default AND deleted_at IS NULL;
CREATE INDEX stores_workspace ON knowledge.stores (workspace_id) WHERE deleted_at IS NULL;

INSERT INTO knowledge.stores (id, workspace_id, kind, name, is_default, created_at, updated_at)
VALUES ('00000000-0000-0000-0000-0000000000b1', NULL, 'builtin', 'Postgres (built-in)', true, now(), now());

CREATE TABLE knowledge.workspace_stores (
    workspace_id    uuid        PRIMARY KEY REFERENCES iam.workspaces (id),
    store_id        uuid        NOT NULL REFERENCES knowledge.stores (id),
    state           text        NOT NULL DEFAULT 'active' CHECK (state IN ('active', 'migrating', 'failed')),
    target_store_id uuid        REFERENCES knowledge.stores (id),
    sources_total   integer     NOT NULL DEFAULT 0,
    sources_done    integer     NOT NULL DEFAULT 0,
    error           text        NOT NULL DEFAULT '',
    locked_at       timestamptz,
    lease_id        uuid,
    updated_at      timestamptz NOT NULL
);
CREATE INDEX workspace_stores_store ON knowledge.workspace_stores (store_id);
CREATE INDEX workspace_stores_target ON knowledge.workspace_stores (target_store_id) WHERE target_store_id IS NOT NULL;
CREATE INDEX workspace_stores_migrating ON knowledge.workspace_stores (locked_at) WHERE state = 'migrating';

-- One pack per source: gzip "CKP1" | count | per chunk id, ordinal, text_hash, text, 1024 halves.
-- Bytes live in the object store (blob_key, a new object per write) when Files:Store = s3, else in content.
CREATE TABLE knowledge.packs (
    workspace_id uuid        NOT NULL,
    source_id    uuid        NOT NULL REFERENCES knowledge.sources (id) ON DELETE CASCADE,
    content_hash text        NOT NULL,
    chunks       integer     NOT NULL,
    bytes        bigint      NOT NULL,
    blob_key     text,
    content      bytea,
    created_at   timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, source_id)
);

-- Quotas: 0 = unlimited. A workspace_quotas row overrides the instance default.
CREATE TABLE knowledge.quota_default (
    id             smallint PRIMARY KEY CHECK (id = 1),
    max_chunks     bigint   NOT NULL DEFAULT 0 CHECK (max_chunks >= 0),
    max_pack_bytes bigint   NOT NULL DEFAULT 0 CHECK (max_pack_bytes >= 0)
);
INSERT INTO knowledge.quota_default (id, max_chunks, max_pack_bytes) VALUES (1, 0, 0);

CREATE TABLE knowledge.workspace_quotas (
    workspace_id   uuid   PRIMARY KEY REFERENCES iam.workspaces (id),
    max_chunks     bigint NOT NULL DEFAULT 0 CHECK (max_chunks >= 0),
    max_pack_bytes bigint NOT NULL DEFAULT 0 CHECK (max_pack_bytes >= 0)
);
