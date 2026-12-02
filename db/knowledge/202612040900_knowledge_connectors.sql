-- Knowledge stage 3 (C-55): connectors sync documents from S3/MinIO, Git (HTTP tarballs), web pages/sitemaps or the push API.
-- Each synced document is a knowledge.sources row with connector_id + external_id + version; unchanged documents are skipped,
-- documents gone from the source are deleted unless keep_deleted. Schedules are 5-field cron + IANA time zone; a worker holds
-- the connector through locked_at + lease_id. Secrets are sealed with SecretBox bound to the connector id.
CREATE TABLE knowledge.connectors (
    id               uuid        PRIMARY KEY,
    workspace_id     uuid        NOT NULL REFERENCES iam.workspaces (id),
    kind             text        NOT NULL CHECK (kind IN ('s3', 'git', 'web', 'push')),
    scope            text        NOT NULL CHECK (scope IN ('workspace', 'private', 'instance')),
    name             text        NOT NULL,
    config           jsonb       NOT NULL DEFAULT '{}',
    secret           bytea,
    key_version      integer,
    secret_hint      text        NOT NULL DEFAULT '',
    cron             text        NOT NULL DEFAULT '',
    timezone         text        NOT NULL DEFAULT 'UTC',
    enabled          boolean     NOT NULL DEFAULT true,
    keep_deleted     boolean     NOT NULL DEFAULT false,
    max_documents    integer     NOT NULL DEFAULT 0,
    owner_user_id    uuid        REFERENCES iam.users (id),
    created_by       uuid        NOT NULL REFERENCES iam.users (id),
    next_run_at      timestamptz,
    run_requested_at timestamptz,
    locked_at        timestamptz,
    lease_id         uuid,
    cursor           text        NOT NULL DEFAULT '',
    last_run_id      uuid,
    purge            boolean     NOT NULL DEFAULT false,
    purged_at        timestamptz,
    created_at       timestamptz NOT NULL,
    updated_at       timestamptz NOT NULL,
    deleted_at       timestamptz,
    CHECK ((scope = 'private') = (owner_user_id IS NOT NULL))
);
CREATE INDEX connectors_workspace ON knowledge.connectors (workspace_id) WHERE deleted_at IS NULL;
CREATE INDEX connectors_due ON knowledge.connectors (next_run_at) WHERE deleted_at IS NULL;
CREATE INDEX connectors_purge ON knowledge.connectors (deleted_at) WHERE purge AND purged_at IS NULL;

CREATE TABLE knowledge.connector_runs (
    id           uuid        PRIMARY KEY,
    connector_id uuid        NOT NULL REFERENCES knowledge.connectors (id),
    workspace_id uuid        NOT NULL,
    status       text        NOT NULL CHECK (status IN ('running', 'succeeded', 'partial', 'failed')),
    trigger      text        NOT NULL CHECK (trigger IN ('schedule', 'manual')),
    cursor       text        NOT NULL DEFAULT '',
    added        integer     NOT NULL DEFAULT 0,
    updated      integer     NOT NULL DEFAULT 0,
    deleted      integer     NOT NULL DEFAULT 0,
    skipped      integer     NOT NULL DEFAULT 0,
    failed       integer     NOT NULL DEFAULT 0,
    error        text        NOT NULL DEFAULT '',
    started_at   timestamptz NOT NULL,
    finished_at  timestamptz
);
CREATE INDEX connector_runs_connector ON knowledge.connector_runs (connector_id, started_at DESC);

ALTER TABLE knowledge.sources ADD COLUMN connector_id uuid REFERENCES knowledge.connectors (id),
    ADD COLUMN external_id text,
    ADD COLUMN version text NOT NULL DEFAULT '',
    ADD COLUMN document_sha256 text NOT NULL DEFAULT '';
CREATE UNIQUE INDEX sources_connector_external ON knowledge.sources (workspace_id, connector_id, external_id)
    WHERE deleted_at IS NULL AND connector_id IS NOT NULL;
CREATE INDEX sources_connector ON knowledge.sources (connector_id) WHERE deleted_at IS NULL AND connector_id IS NOT NULL;
