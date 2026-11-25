-- copilot:query GetLoginUser :one
SELECT id, password_hash, failed_logins, locked_until FROM iam.users WHERE lower(email) = lower(@email) AND disabled_at IS NULL;
