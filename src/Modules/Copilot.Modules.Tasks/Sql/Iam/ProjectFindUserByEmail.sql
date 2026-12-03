-- copilot:query ProjectFindUserByEmail :scalar
-- copilot:no-workspace members are invited by the email of an existing account.
SELECT id FROM iam.users WHERE lower(email) = lower(@email) AND disabled_at IS NULL;
