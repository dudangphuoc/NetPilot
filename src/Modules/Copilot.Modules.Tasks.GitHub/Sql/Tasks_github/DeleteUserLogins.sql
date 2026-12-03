-- copilot:query DeleteUserLogins :exec
-- copilot:no-workspace a sign-in belongs to its user; workspace_id only names the App it was started with.
-- Drops the given sign-in and every expired one of the user.
DELETE FROM tasks_github.user_logins WHERE user_id = @user_id AND (id = @id OR expires_at <= @now);
