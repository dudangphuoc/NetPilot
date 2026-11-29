-- Evals (1.10, H09): cases with deterministic criteria (text contains / does not contain, tools called), run against
-- the live model; a 👎 can be turned into a case. Results kept per suite run.
CREATE SCHEMA evals;

CREATE TABLE evals.cases (
    id                uuid PRIMARY KEY,
    workspace_id      uuid        NOT NULL REFERENCES iam.workspaces (id),
    name              text        NOT NULL CHECK (length(name) BETWEEN 1 AND 200),
    agent             text        NOT NULL,
    input             text        NOT NULL CHECK (length(input) BETWEEN 1 AND 20000),
    criteria          jsonb       NOT NULL,
    source_message_id uuid,
    created_at        timestamptz NOT NULL,
    updated_at        timestamptz NOT NULL,
    deleted_at        timestamptz
);
CREATE INDEX cases_workspace ON evals.cases (workspace_id) WHERE deleted_at IS NULL;

CREATE TABLE evals.runs (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    started_by   uuid        NOT NULL REFERENCES iam.users (id),
    status       text        NOT NULL CHECK (status IN ('running', 'completed', 'failed')),
    total        integer     NOT NULL,
    passed       integer     NOT NULL DEFAULT 0,
    results      jsonb       NOT NULL DEFAULT '[]',
    started_at   timestamptz NOT NULL,
    finished_at  timestamptz
);
CREATE INDEX eval_runs_workspace ON evals.runs (workspace_id, started_at DESC);
