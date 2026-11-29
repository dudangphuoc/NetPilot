-- The environment a run belongs to (C-33): dev (Playground, Evals) or prod (Chatbox, API).
ALTER TABLE runs.runs ADD COLUMN environment text NOT NULL DEFAULT 'prod' CHECK (environment IN ('dev', 'prod'));
CREATE INDEX runs_workspace_env_created ON runs.runs (workspace_id, environment, created_at);
