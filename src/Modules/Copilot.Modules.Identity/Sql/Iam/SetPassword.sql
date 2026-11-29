-- copilot:query SetPassword :exec
UPDATE iam.users SET password_hash = @password_hash, failed_logins = 0, locked_until = NULL WHERE id = @id;
