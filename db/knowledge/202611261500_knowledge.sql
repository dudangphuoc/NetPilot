-- Knowledge (C-31): documents of a workspace (or of one chat thread) split into chunks with bge-m3 embeddings
-- (pgvector) and an entity graph (Apache AGE graph "kgraph" — AGE makes a schema per graph). Processed in the background (status).
CREATE EXTENSION IF NOT EXISTS vector;
CREATE EXTENSION IF NOT EXISTS age;
SELECT ag_catalog.create_graph('kgraph') WHERE NOT EXISTS (SELECT 1 FROM ag_catalog.ag_graph WHERE name = 'kgraph');
CREATE SCHEMA knowledge;

CREATE TABLE knowledge.sources (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    thread_id    uuid,
    file_id      uuid        NOT NULL,
    name         text        NOT NULL,
    media_type   text        NOT NULL,
    status       text        NOT NULL CHECK (status IN ('queued', 'processing', 'ready', 'failed')),
    stage        text        NOT NULL DEFAULT '',
    error        text        NOT NULL DEFAULT '',
    chunks       integer     NOT NULL DEFAULT 0,
    entities     integer     NOT NULL DEFAULT 0,
    relations    integer     NOT NULL DEFAULT 0,
    created_by   uuid        NOT NULL REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    locked_at    timestamptz,
    deleted_at   timestamptz
);
CREATE INDEX sources_workspace ON knowledge.sources (workspace_id, created_at DESC) WHERE deleted_at IS NULL;
CREATE INDEX sources_queued ON knowledge.sources (created_at) WHERE status = 'queued';

CREATE TABLE knowledge.chunks (
    id           uuid PRIMARY KEY,
    source_id    uuid         NOT NULL REFERENCES knowledge.sources (id) ON DELETE CASCADE,
    workspace_id uuid         NOT NULL,
    thread_id    uuid,
    ordinal      integer      NOT NULL,
    text         text         NOT NULL,
    embedding    vector(1024) NOT NULL,
    created_at   timestamptz  NOT NULL
);
CREATE INDEX chunks_source ON knowledge.chunks (source_id, ordinal);
CREATE INDEX chunks_embedding ON knowledge.chunks USING hnsw (embedding vector_cosine_ops);
