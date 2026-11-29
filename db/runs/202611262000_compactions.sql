-- Thread compaction (C-32): a summary of a branch up to a message; later turns on that branch send the summary (as a
-- second system message) instead of the older messages. Requested by the user (/compact) or automatically when the
-- last model call filled Chat:AutoCompactPercent of the model's context window; a background worker writes it.
CREATE TABLE runs.compactions (
    id              uuid PRIMARY KEY,
    thread_id       uuid        NOT NULL REFERENCES runs.threads (id),
    upto_message_id uuid        NOT NULL REFERENCES runs.messages (id),
    workspace_id    uuid REFERENCES iam.workspaces (id),
    requested_by    uuid        NOT NULL REFERENCES iam.users (id),
    trigger         text        NOT NULL CHECK (trigger IN ('manual', 'auto')),
    instructions    text        NOT NULL DEFAULT '',
    status          text        NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'running', 'done', 'failed')),
    summary         text        NOT NULL DEFAULT '',
    messages        int         NOT NULL DEFAULT 0,
    tokens_before   bigint      NOT NULL DEFAULT 0,
    tokens_after    bigint      NOT NULL DEFAULT 0,
    model           text        NOT NULL DEFAULT '',
    error           text        NOT NULL DEFAULT '',
    locked_at       timestamptz,
    created_at      timestamptz NOT NULL,
    done_at         timestamptz
);
CREATE INDEX compactions_thread ON runs.compactions (thread_id, created_at);
CREATE INDEX compactions_open ON runs.compactions (created_at) WHERE status IN ('pending', 'running');
CREATE UNIQUE INDEX compactions_one_open ON runs.compactions (thread_id) WHERE status IN ('pending', 'running');
