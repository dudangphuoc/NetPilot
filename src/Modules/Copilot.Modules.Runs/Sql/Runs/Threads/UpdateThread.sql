-- copilot:query UpdateThread :exec
-- copilot:no-workspace only the thread's own user (user_id filter)
UPDATE runs.threads SET title = coalesce(@title, title), pinned = coalesce(@pinned, pinned),
    deleted_at = CASE WHEN @delete THEN @now ELSE deleted_at END, updated_at = @now
WHERE id = @id AND user_id = @user_id AND deleted_at IS NULL;
