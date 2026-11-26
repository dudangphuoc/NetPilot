-- Run queue (1.5): every run start / resume is written in the command's transaction, then claimed by a node with
-- FOR UPDATE SKIP LOCKED (one node per job, a per-node concurrency limit); a job left 'taken' by a dead node is failed
-- at that node's next start and its run is swept to 'interrupted'.
CREATE TABLE runs.queue (
    id         uuid PRIMARY KEY,
    run_id     text        NOT NULL,
    kind       text        NOT NULL CHECK (kind IN ('start', 'resume')),
    payload    jsonb       NOT NULL,
    state      text        NOT NULL DEFAULT 'queued' CHECK (state IN ('queued', 'taken', 'done', 'failed')),
    locked_by  text,
    locked_at  timestamptz,
    created_at timestamptz NOT NULL,
    done_at    timestamptz
);
CREATE INDEX queue_ready ON runs.queue (created_at) WHERE state = 'queued';
