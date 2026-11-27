-- copilot:query MarkEmailVerified :exec
UPDATE iam.users SET email_verified_at = coalesce(email_verified_at, @now) WHERE id = @user_id;
