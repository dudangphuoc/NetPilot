-- copilot:query CommentUpdate :exec
UPDATE tasks.item_comments SET body = @body, edited_at = @now WHERE workspace_id = @workspace_id AND id = @id AND deleted_at IS NULL;
