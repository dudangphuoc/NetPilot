-- copilot:query SetUserLoginPoll :exec
-- copilot:no-workspace a sign-in belongs to its user; workspace_id only names the App it was started with.
UPDATE tasks_github.user_logins SET interval_seconds = @interval_seconds, next_poll_at = @next_poll_at WHERE id = @id AND user_id = @user_id;
