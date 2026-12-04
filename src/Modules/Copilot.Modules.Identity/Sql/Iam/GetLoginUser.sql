-- copilot:query GetLoginUser :one
SELECT id, password_hash, failed_logins, locked_until, email_verified_at IS NOT NULL AS email_verified
FROM iam.users WHERE lower(email) = lower(@email) AND (disabled_at IS NULL OR status = 'offboarded');
