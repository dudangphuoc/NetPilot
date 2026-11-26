-- Environments (C-33, S-06): what dev and prod of a workspace pin (agent / template / policy versions, limits, daily
-- token budget, model per tier, flags) as one JSON document; absent entries follow the latest. Promotion copies dev's
-- effective values into prod. Runs record their environment (budget per environment and day).
CREATE TABLE agents.environments (
    workspace_id  uuid        NOT NULL REFERENCES iam.workspaces (id),
    name          text        NOT NULL CHECK (name IN ('dev', 'prod')),
    settings      jsonb       NOT NULL,
    updated_by    uuid        REFERENCES iam.users (id),
    updated_at    timestamptz NOT NULL,
    promoted_at   timestamptz,
    PRIMARY KEY (workspace_id, name)
);
