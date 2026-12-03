-- copilot:query MarkCommentPushed :exec
-- @external_id is '<system>:<id in that system>'.
UPDATE tasks.item_comments SET external_id = @external_id
WHERE workspace_id = @workspace_id AND id = @id AND source = 'copilot' AND external_id IS NULL;
