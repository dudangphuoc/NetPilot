-- copilot:query MarkCommentSkipped :exec
-- The target system refused the comment for good; @push_error is '<system> <status>: <detail>'.
UPDATE tasks.item_comments SET push_error = left(@push_error, 400)
WHERE workspace_id = @workspace_id AND id = @id AND source = 'copilot' AND external_id IS NULL;
