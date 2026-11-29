-- copilot:query RecordLoginFailure :exec
UPDATE iam.users
SET failed_logins = failed_logins + 1,
    locked_until = CASE WHEN failed_logins + 1 >= @max_failures THEN @locked_until ELSE locked_until END
WHERE id = @id;
