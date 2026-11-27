-- Email flows (C-46): a verified address, one-time links (verify sign-up, reset password) and an outbox the mail
-- worker drains over SMTP. Existing users count as verified.
ALTER TABLE iam.users ADD COLUMN email_verified_at timestamptz;
UPDATE iam.users SET email_verified_at = created_at;

CREATE TABLE iam.email_tokens (
    token_hash text PRIMARY KEY,
    user_id    uuid        NOT NULL REFERENCES iam.users (id) ON DELETE CASCADE,
    purpose    text        NOT NULL CHECK (purpose IN ('verify', 'reset')),
    created_at timestamptz NOT NULL,
    expires_at timestamptz NOT NULL,
    used_at    timestamptz
);
CREATE INDEX email_tokens_user ON iam.email_tokens (user_id, purpose, created_at DESC);

CREATE TABLE iam.mail_outbox (
    id          uuid PRIMARY KEY,
    kind        text        NOT NULL,
    to_address  text        NOT NULL,
    subject     text        NOT NULL,
    text_body   text        NOT NULL,
    html_body   text        NOT NULL,
    created_at  timestamptz NOT NULL,
    send_after  timestamptz NOT NULL,
    attempts    int         NOT NULL DEFAULT 0,
    state       text        NOT NULL DEFAULT 'pending',
    sent_at     timestamptz,
    last_error  text
);
CREATE INDEX mail_outbox_pending ON iam.mail_outbox (send_after) WHERE state = 'pending';
