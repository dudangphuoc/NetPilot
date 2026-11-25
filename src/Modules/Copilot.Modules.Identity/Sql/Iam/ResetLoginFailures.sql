-- copilot:query ResetLoginFailures :exec
UPDATE iam.users SET failed_logins = 0, locked_until = NULL WHERE id = @id;
