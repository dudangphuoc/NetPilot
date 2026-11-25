-- Runs (H07): every run with its latest checkpoint, the ordered event log (what clients replay with after_seq) and
-- approvals waiting for a person. heartbeat_at lets a restarted server mark lost runs 'interrupted'.
CREATE SCHEMA runs;

CREATE TABLE runs.runs (
    id            text PRIMARY KEY,
    workspace_id  uuid REFERENCES iam.workspaces (id),
    user_id       uuid REFERENCES iam.users (id),
    thread_id     text        NOT NULL,
    agent         text        NOT NULL,
    agent_version int         NOT NULL,
    status        text        NOT NULL CHECK (status IN ('running', 'suspended', 'completed', 'failed', 'cancelled', 'interrupted')),
    checkpoint    jsonb       NOT NULL,
    input_tokens  bigint      NOT NULL,
    output_tokens bigint      NOT NULL,
    created_at    timestamptz NOT NULL,
    updated_at    timestamptz NOT NULL,
    heartbeat_at  timestamptz NOT NULL
);
CREATE INDEX runs_workspace_created ON runs.runs (workspace_id, created_at DESC);
CREATE INDEX runs_user_created ON runs.runs (user_id, created_at DESC);
CREATE INDEX runs_running ON runs.runs (heartbeat_at) WHERE status = 'running';

CREATE TABLE runs.events (
    run_id  text        NOT NULL,
    seq     bigint      NOT NULL,
    at      timestamptz NOT NULL,
    type    text        NOT NULL,
    payload jsonb       NOT NULL,
    PRIMARY KEY (run_id, seq)
);

CREATE TABLE runs.approvals (
    id            text PRIMARY KEY,
    run_id        text        NOT NULL,
    workspace_id  uuid REFERENCES iam.workspaces (id),
    call_id       text        NOT NULL,
    tool          text        NOT NULL,
    args          jsonb       NOT NULL,
    rule          text        NOT NULL,
    status        text        NOT NULL CHECK (status IN ('pending', 'approved', 'rejected')),
    args_override jsonb,
    decided_by    uuid REFERENCES iam.users (id),
    decided_at    timestamptz,
    created_at    timestamptz NOT NULL
);
CREATE INDEX approvals_pending ON runs.approvals (workspace_id, created_at) WHERE status = 'pending';
