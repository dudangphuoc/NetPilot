-- Joining a project (plan 13 D7, D8): an invite accepted by the invited email, or a join request approved by an owner/admin.
-- Tokens are stored as SHA-256 only; every membership change leaves one audit row.
CREATE TABLE tasks.project_invites (
    id          uuid        PRIMARY KEY,
    project_id  uuid        NOT NULL REFERENCES tasks.projects (id) ON DELETE CASCADE,
    name        text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 80),
    email       text        NOT NULL CHECK (length(email) BETWEEN 3 AND 254),
    role        text        NOT NULL CHECK (role IN ('admin', 'write', 'read')),
    token_hash  text        NOT NULL UNIQUE,
    created_by  uuid        NOT NULL REFERENCES iam.users (id),
    created_at  timestamptz NOT NULL,
    expires_at  timestamptz NOT NULL,
    accepted_at timestamptz,
    accepted_by uuid REFERENCES iam.users (id),
    revoked_at  timestamptz
);
CREATE INDEX project_invites_project ON tasks.project_invites (project_id, created_at DESC);
CREATE INDEX project_invites_email ON tasks.project_invites (lower(email));

CREATE TABLE tasks.project_join_requests (
    id         uuid        PRIMARY KEY,
    project_id uuid        NOT NULL REFERENCES tasks.projects (id) ON DELETE CASCADE,
    user_id    uuid        NOT NULL REFERENCES iam.users (id),
    role       text        NOT NULL CHECK (role IN ('write', 'read')),
    message    text        NOT NULL DEFAULT '' CHECK (length(message) <= 500),
    created_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL,
    decided_at timestamptz,
    decided_by uuid REFERENCES iam.users (id),
    decision   text CHECK (decision IN ('approved', 'rejected', 'expired', 'cancelled'))
);
CREATE INDEX project_join_requests_project ON tasks.project_join_requests (project_id, decided_at);
CREATE INDEX project_join_requests_user ON tasks.project_join_requests (user_id, created_at DESC);
CREATE UNIQUE INDEX project_join_requests_open ON tasks.project_join_requests (project_id, user_id) WHERE decided_at IS NULL;

CREATE TABLE tasks.project_access_audit (
    id             uuid        PRIMARY KEY,
    project_id     uuid        NOT NULL REFERENCES tasks.projects (id) ON DELETE CASCADE,
    actor_id       uuid,
    target_user_id uuid,
    target_email   text,
    action         text        NOT NULL CHECK (action IN ('invite_created', 'invite_revoked', 'invite_accepted', 'request_created', 'request_approved',
                                   'request_rejected', 'request_cancelled', 'role_changed', 'member_removed', 'owner_transferred', 'offboarded', 'handover',
                                   'published', 'unpublished')),
    role           text,
    created_at     timestamptz NOT NULL
);
CREATE INDEX project_access_audit_project ON tasks.project_access_audit (project_id, created_at DESC);

ALTER TABLE tasks.projects ADD COLUMN join_code text UNIQUE;
