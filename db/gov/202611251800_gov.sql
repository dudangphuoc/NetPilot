-- Governance (H05, C-13): policy packs per workspace (YAML, same format as AgentGovernance, versioned), kill switches
-- (instance or workspace) and the audit log of administrative actions, approvals and governed tool calls.
CREATE SCHEMA gov;

CREATE TABLE gov.policies (
    id           uuid PRIMARY KEY,
    workspace_id uuid        NOT NULL REFERENCES iam.workspaces (id),
    version      int         NOT NULL,
    yaml         text        NOT NULL,
    created_by   uuid        REFERENCES iam.users (id),
    created_at   timestamptz NOT NULL,
    UNIQUE (workspace_id, version)
);

CREATE TABLE gov.kill_switches (
    id           uuid PRIMARY KEY,
    workspace_id uuid        REFERENCES iam.workspaces (id),
    active       boolean     NOT NULL,
    reason       text        NOT NULL,
    set_by       uuid        REFERENCES iam.users (id),
    set_at       timestamptz NOT NULL
);
CREATE UNIQUE INDEX kill_switches_scope ON gov.kill_switches (coalesce(workspace_id, '00000000-0000-0000-0000-000000000000'::uuid));

CREATE TABLE gov.audit (
    id           uuid PRIMARY KEY,
    at           timestamptz NOT NULL,
    workspace_id uuid,
    actor        uuid,
    action       text        NOT NULL,
    target       text        NOT NULL,
    detail       jsonb       NOT NULL
);
CREATE INDEX audit_workspace_at ON gov.audit (workspace_id, at DESC);
