-- Sign-up approval and offboarding (plan 13 D5, D6): 'pending' until an instance admin approves, 'offboarded' after leaving.
-- The default keeps every existing account and every existing create path (CreateUser, BootstrapInstance, BotPerson) active.
ALTER TABLE iam.users
    ADD COLUMN status text NOT NULL DEFAULT 'active' CHECK (status IN ('pending', 'active', 'offboarded')),
    ADD COLUMN status_changed_at timestamptz,
    ADD COLUMN status_changed_by uuid,
    ADD COLUMN integrations_admin boolean NOT NULL DEFAULT false;
CREATE INDEX users_pending ON iam.users (created_at) WHERE status = 'pending';
