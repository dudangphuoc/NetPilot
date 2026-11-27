-- copilot:query GetMailUser :one
SELECT id, email, name, email_verified_at IS NOT NULL AS email_verified
FROM iam.users WHERE lower(email) = lower(@email) AND disabled_at IS NULL;
