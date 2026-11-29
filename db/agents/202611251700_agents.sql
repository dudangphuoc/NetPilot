-- Agents (H06): versioned manifests per workspace (draft → published, published rows are immutable) and versioned
-- prompt templates used as partials ({{> key}}).
CREATE SCHEMA agents;

CREATE TABLE agents.definitions (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    key          text        NOT NULL,
    version      int         NOT NULL,
    state        text        NOT NULL CHECK (state IN ('draft', 'published', 'archived')),
    name         text        NOT NULL,
    description  text        NOT NULL,
    spec         jsonb       NOT NULL,
    created_by   uuid        REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    published_at timestamptz,
    UNIQUE (workspace_id, key, version)
);
CREATE UNIQUE INDEX definitions_one_draft ON agents.definitions (workspace_id, key) WHERE state = 'draft';

CREATE TABLE agents.templates (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    key          text        NOT NULL,
    version      int         NOT NULL,
    body         text        NOT NULL,
    created_by   uuid        REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, key, version)
);
