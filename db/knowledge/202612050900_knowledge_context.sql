-- Knowledge stage 4 (C-56): working context packs (shared, workspace, personal) of Markdown items with summaries made without an LLM,
-- kept versions, chunk embeddings in the main database for semantic search, instance-wide token budgets, and connectors that target a pack.
CREATE TABLE knowledge.context_packs (
    id            uuid        PRIMARY KEY,
    layer         text        NOT NULL CHECK (layer IN ('shared', 'workspace', 'personal')),
    workspace_id  uuid        REFERENCES iam.workspaces (id),
    owner_user_id uuid        REFERENCES iam.users (id),
    name          text        NOT NULL,
    title         text        NOT NULL DEFAULT '',
    description   text        NOT NULL DEFAULT '',
    auto_inject   boolean     NOT NULL DEFAULT false,
    mcp_server    text        NOT NULL DEFAULT '',
    version       integer     NOT NULL DEFAULT 1,
    created_by    uuid        NOT NULL REFERENCES iam.users (id),
    created_at    timestamptz NOT NULL,
    updated_at    timestamptz NOT NULL,
    deleted_at    timestamptz,
    CHECK ((layer = 'shared') = (workspace_id IS NULL)),
    CHECK ((layer = 'personal') = (owner_user_id IS NOT NULL))
);
CREATE UNIQUE INDEX context_packs_name ON knowledge.context_packs (layer, coalesce(workspace_id, '00000000-0000-0000-0000-000000000000'::uuid),
    coalesce(owner_user_id, '00000000-0000-0000-0000-000000000000'::uuid), name) WHERE deleted_at IS NULL;
CREATE INDEX context_packs_workspace ON knowledge.context_packs (workspace_id) WHERE deleted_at IS NULL;
CREATE INDEX context_packs_mcp ON knowledge.context_packs (mcp_server) WHERE deleted_at IS NULL AND mcp_server <> '';

ALTER TABLE knowledge.connectors ADD COLUMN target text NOT NULL DEFAULT 'sources' CHECK (target IN ('sources', 'context')),
    ADD COLUMN context_pack_id uuid REFERENCES knowledge.context_packs (id);
ALTER TABLE knowledge.connectors ADD CONSTRAINT connectors_target_pack CHECK ((target = 'context') = (context_pack_id IS NOT NULL));

CREATE TABLE knowledge.context_items (
    id                    uuid        PRIMARY KEY,
    pack_id               uuid        NOT NULL REFERENCES knowledge.context_packs (id),
    path                  text        NOT NULL,
    kind                  text        NOT NULL CHECK (kind IN ('skill', 'agent', 'hook', 'style', 'tool', 'rule', 'doc')),
    kind_manual           boolean     NOT NULL DEFAULT false,
    title                 text        NOT NULL,
    summary               text        NOT NULL,
    summary_manual        boolean     NOT NULL DEFAULT false,
    summary_source_sha256 text        NOT NULL DEFAULT '',
    content               text        NOT NULL,
    content_sha256        text        NOT NULL,
    version               integer     NOT NULL DEFAULT 1,
    external_version      text        NOT NULL DEFAULT '',
    connector_id          uuid        REFERENCES knowledge.connectors (id),
    embed_status          text        NOT NULL DEFAULT 'queued' CHECK (embed_status IN ('queued', 'processing', 'ready', 'failed')),
    embed_error           text        NOT NULL DEFAULT '',
    embed_attempts        integer     NOT NULL DEFAULT 0,
    locked_at             timestamptz,
    last_used_at          timestamptz,
    stale                 boolean     NOT NULL DEFAULT false,
    created_at            timestamptz NOT NULL,
    updated_at            timestamptz NOT NULL,
    deleted_at            timestamptz
);
CREATE UNIQUE INDEX context_items_path ON knowledge.context_items (pack_id, path) WHERE deleted_at IS NULL;
CREATE INDEX context_items_connector ON knowledge.context_items (connector_id) WHERE deleted_at IS NULL AND connector_id IS NOT NULL;
CREATE INDEX context_items_embed ON knowledge.context_items (updated_at) WHERE deleted_at IS NULL AND embed_status <> 'ready';

CREATE TABLE knowledge.context_item_versions (
    item_id        uuid        NOT NULL REFERENCES knowledge.context_items (id),
    version        integer     NOT NULL,
    kind           text        NOT NULL,
    title          text        NOT NULL,
    summary        text        NOT NULL,
    content        text        NOT NULL,
    content_sha256 text        NOT NULL,
    created_by     uuid        NOT NULL REFERENCES iam.users (id),
    created_at     timestamptz NOT NULL,
    PRIMARY KEY (item_id, version)
);

CREATE TABLE knowledge.context_chunks (
    item_id   uuid           NOT NULL REFERENCES knowledge.context_items (id),
    ordinal   integer        NOT NULL,
    text      text           NOT NULL,
    text_hash text           NOT NULL,
    embedding halfvec(1024)  NOT NULL,
    PRIMARY KEY (item_id, ordinal)
);

CREATE TABLE knowledge.context_settings (
    id               integer PRIMARY KEY CHECK (id = 1),
    shared_tokens    integer NOT NULL,
    workspace_tokens integer NOT NULL,
    personal_tokens  integer NOT NULL,
    mcp_tokens       integer NOT NULL,
    summary_tokens   integer NOT NULL,
    stale_days       integer NOT NULL,
    keep_versions    integer NOT NULL
);
INSERT INTO knowledge.context_settings VALUES (1, 1200, 1200, 600, 1500, 300, 90, 5);
