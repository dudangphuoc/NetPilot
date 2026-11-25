-- Kernel tables shared by every module: outbox (20/02 §3) and the background job queue.
CREATE TABLE platform.outbox (
    id            uuid PRIMARY KEY,
    type          text        NOT NULL,
    payload       bytea       NOT NULL,
    occurred_at   timestamptz NOT NULL,
    dispatched_at timestamptz,
    attempts      int         NOT NULL DEFAULT 0,
    state         text        NOT NULL DEFAULT 'pending'
);
CREATE INDEX outbox_pending ON platform.outbox (occurred_at) WHERE state = 'pending';

CREATE TABLE platform.jobs (
    id          uuid PRIMARY KEY,
    kind        text        NOT NULL,
    payload     jsonb       NOT NULL DEFAULT '{}',
    run_after   timestamptz NOT NULL,
    locked_by   text,
    locked_at   timestamptz,
    attempts    int         NOT NULL DEFAULT 0,
    state       text        NOT NULL DEFAULT 'queued',
    created_at  timestamptz NOT NULL
);
CREATE INDEX jobs_ready ON platform.jobs (run_after) WHERE state = 'queued';
