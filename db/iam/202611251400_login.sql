-- 1.2b sign-in: password (PBKDF2), lockout after repeated failures, browser sessions (cookie, token cps_ stored as HMAC).
ALTER TABLE iam.users ADD COLUMN password_hash text;
ALTER TABLE iam.users ADD COLUMN failed_logins int NOT NULL DEFAULT 0;
ALTER TABLE iam.users ADD COLUMN locked_until timestamptz;

CREATE TABLE iam.sessions (
    id           uuid PRIMARY KEY,
    user_id      uuid        NOT NULL REFERENCES iam.users (id),
    token_hash   text        NOT NULL UNIQUE,
    user_agent   text        NOT NULL,
    created_at   timestamptz NOT NULL,
    last_seen_at timestamptz NOT NULL,
    expires_at   timestamptz NOT NULL,
    revoked_at   timestamptz
);
CREATE INDEX sessions_user ON iam.sessions (user_id) WHERE revoked_at IS NULL;
