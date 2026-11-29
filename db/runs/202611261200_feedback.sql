-- 👍/👎 on an assistant answer (1.9, H09): one vote per user per message, with an optional reason; 👎 can become an
-- eval case (module evals). workspace_id is the thread's workspace, kept here for the DevTools list.
CREATE TABLE runs.feedback (
    message_id   uuid        NOT NULL REFERENCES runs.messages (id),
    user_id      uuid        NOT NULL REFERENCES iam.users (id),
    workspace_id uuid        REFERENCES iam.workspaces (id),
    rating       smallint    NOT NULL CHECK (rating IN (-1, 1)),
    reason       text        NOT NULL DEFAULT '' CHECK (length(reason) <= 2000),
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    PRIMARY KEY (message_id, user_id)
);
CREATE INDEX feedback_workspace ON runs.feedback (workspace_id, updated_at DESC);
