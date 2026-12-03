-- copilot:query MarkWorklogPushed :exec
-- @external_id is '<system>:<id in that system>'.
UPDATE tasks.item_worklogs SET external_id = @external_id
WHERE workspace_id = @workspace_id AND id = @id AND source = 'copilot' AND external_id IS NULL;
