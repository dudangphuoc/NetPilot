-- copilot:query FindUserByEmail :scalar
SELECT id FROM iam.users WHERE lower(email) = lower(@email) AND disabled_at IS NULL;
