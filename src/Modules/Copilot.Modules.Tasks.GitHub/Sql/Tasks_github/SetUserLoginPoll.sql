-- copilot:query SetUserLoginPoll :exec
UPDATE tasks_github.user_logins SET interval_seconds = @interval_seconds, next_poll_at = @next_poll_at WHERE id = @id AND user_id = @user_id;
