-- Project bot (C-63, plan 11 D28). The bot is a user without password per project (bot_user_id): a write member of the project,
-- linked to the person "BOT" so its changes carry that actor. bot_thread_id is the fixed "BOT" thread in runs.threads of the
-- hidden workspace. bot_jobs are scheduled like C-55 (cron + IANA zone, lease, SKIP LOCKED); bot_runs keeps the last 50 runs.
ALTER TABLE tasks.projects
    ADD COLUMN bot_user_id uuid REFERENCES iam.users (id),
    ADD COLUMN bot_thread_id uuid;

CREATE TABLE tasks.bot_jobs (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid        NOT NULL,
    kind         text        NOT NULL CHECK (kind IN ('daily_digest', 'triage', 'pr_review', 'release_draft', 'sprint_report')),
    cron         text        NOT NULL CHECK (length(cron) BETWEEN 1 AND 120),
    timezone     text        NOT NULL DEFAULT 'UTC' CHECK (length(timezone) BETWEEN 1 AND 64),
    enabled      boolean     NOT NULL DEFAULT true,
    settings     jsonb       NOT NULL DEFAULT '{}'::jsonb,
    next_run_at  timestamptz,
    locked_at    timestamptz,
    lease_id     uuid,
    last_run_id  text,
    updated_by   uuid REFERENCES iam.users (id),
    updated_at   timestamptz NOT NULL,
    UNIQUE (project_id, kind),
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id) ON DELETE CASCADE
);
CREATE INDEX bot_jobs_due ON tasks.bot_jobs (next_run_at) WHERE enabled;

CREATE TABLE tasks.bot_runs (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    project_id   uuid        NOT NULL,
    job_id       uuid REFERENCES tasks.bot_jobs (id) ON DELETE SET NULL,
    kind         text        NOT NULL CHECK (kind IN ('daily_digest', 'triage', 'pr_review', 'release_draft', 'sprint_report')),
    trigger      text        NOT NULL CHECK (trigger IN ('schedule', 'manual')),
    status       text        NOT NULL CHECK (status IN ('pending', 'queued', 'missing_provider', 'failed')),
    run_id       text,
    message_id   uuid,
    error        text CHECK (error IS NULL OR length(error) <= 2000),
    started_by   uuid REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    FOREIGN KEY (workspace_id, project_id) REFERENCES tasks.projects (workspace_id, id) ON DELETE CASCADE
);
CREATE INDEX bot_runs_project ON tasks.bot_runs (workspace_id, project_id, created_at DESC);
