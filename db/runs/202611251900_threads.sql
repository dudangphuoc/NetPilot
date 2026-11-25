-- Threads (H07, 1.6): conversations of the Chatbox. Messages form a tree (parent_id) so editing a question or
-- regenerating an answer opens a branch; thread_runs links a run to the user message it answers.
CREATE TABLE runs.threads (
    id           uuid PRIMARY KEY,
    workspace_id uuid REFERENCES iam.workspaces (id),
    user_id      uuid        NOT NULL REFERENCES iam.users (id),
    agent        text        NOT NULL,
    title        text        NOT NULL,
    pinned       boolean     NOT NULL DEFAULT false,
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    deleted_at   timestamptz
);
CREATE INDEX threads_user_updated ON runs.threads (user_id, workspace_id, updated_at DESC) WHERE deleted_at IS NULL;

CREATE TABLE runs.messages (
    id         uuid PRIMARY KEY,
    thread_id  uuid        NOT NULL REFERENCES runs.threads (id),
    parent_id  uuid REFERENCES runs.messages (id),
    role       text        NOT NULL CHECK (role IN ('user', 'assistant')),
    text       text        NOT NULL,
    run_id     text,
    created_at timestamptz NOT NULL
);
CREATE INDEX messages_thread ON runs.messages (thread_id, created_at);

CREATE TABLE runs.thread_runs (
    run_id          text PRIMARY KEY,
    thread_id       uuid        NOT NULL REFERENCES runs.threads (id),
    user_message_id uuid        NOT NULL REFERENCES runs.messages (id),
    created_at      timestamptz NOT NULL
);
