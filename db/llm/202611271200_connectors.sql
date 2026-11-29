-- Account connectors (C-36): the user's GitHub Copilot plan used as a model through the connector sidecar. Only ever
-- owned by a user, so nobody spends another person's plan.
ALTER TABLE llm.connections DROP CONSTRAINT connections_provider_type_check;
ALTER TABLE llm.connections ADD CONSTRAINT connections_provider_type_check
    CHECK (provider_type IN ('open_ai_compatible', 'anthropic', 'type_safe', 'deep_seek', 'github_copilot'));
ALTER TABLE llm.connections ADD CONSTRAINT connections_connector_user_only
    CHECK (provider_type <> 'github_copilot' OR owner_kind = 'user');

-- A GitHub device-flow sign-in in progress; the device code is sealed (SecretBox, AAD = id) and the row dies with it.
CREATE TABLE llm.connector_logins (
    id               uuid PRIMARY KEY,
    user_id          uuid        NOT NULL REFERENCES iam.users (id),
    device_code      bytea       NOT NULL,
    key_version      int         NOT NULL,
    interval_seconds int         NOT NULL,
    next_poll_at     timestamptz NOT NULL,
    expires_at       timestamptz NOT NULL,
    created_at       timestamptz NOT NULL
);
CREATE INDEX connector_logins_user ON llm.connector_logins (user_id);
