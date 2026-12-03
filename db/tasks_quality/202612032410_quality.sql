-- Tasks.Quality (C-57, W7): per-person monthly metrics (Q7: done count, median cycle time, on-time rate, reopen rate,
-- changes-requested rounds per merged PR; no overall score). A month is the UTC calendar month stored as its first day.
-- A recompute replaces every row of (workspace, month); a metric with an empty sample is not written. Rows older than
-- 24 months are deleted by the daily worker (Q13); tasks.admin may delete earlier months by hand.
CREATE SCHEMA tasks_quality;

CREATE TABLE tasks_quality.snapshots (
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    person_id    uuid        NOT NULL,
    month        date        NOT NULL CHECK (extract(day FROM month) = 1),
    metric       text        NOT NULL CHECK (metric ~ '^[a-z][a-z0-9_]{0,59}$'),
    value        numeric     NOT NULL,
    sample       integer     NOT NULL CHECK (sample > 0),
    computed_at  timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, person_id, month, metric),
    FOREIGN KEY (workspace_id, person_id) REFERENCES tasks.people (workspace_id, id)
);
CREATE INDEX snapshots_month ON tasks_quality.snapshots (workspace_id, month);

-- One row per workspace whose quality policy is on; the worker leases a due row (FOR UPDATE SKIP LOCKED, D10) and moves
-- next_run_at one day ahead after a run, one hour after a failure.
CREATE TABLE tasks_quality.schedules (
    workspace_id uuid PRIMARY KEY REFERENCES iam.workspaces (id),
    next_run_at  timestamptz NOT NULL,
    locked_at    timestamptz,
    lease_id     uuid,
    last_run_at  timestamptz,
    last_error   text CHECK (last_error IS NULL OR length(last_error) <= 1000)
);
CREATE INDEX schedules_due ON tasks_quality.schedules (next_run_at);
