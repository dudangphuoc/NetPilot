-- copilot:query DeleteUserLogins :exec
-- Drops the given sign-in and every expired one of the user.
DELETE FROM tasks_github.user_logins WHERE user_id = @user_id AND (id = @id OR expires_at <= @now);
