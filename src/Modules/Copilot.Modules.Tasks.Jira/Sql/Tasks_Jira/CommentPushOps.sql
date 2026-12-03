-- copilot:query CommentPushOps :many
-- Comment operations queued in the item's outbox row ("comment_update:<id>" / "comment_delete:<id>"), read while the pusher holds the row.
SELECT f AS op
FROM tasks_jira.outbox o, jsonb_array_elements_text(o.fields) AS f
WHERE o.workspace_id = @workspace_id AND o.item_id = @item_id AND (f LIKE 'comment_update:%' OR f LIKE 'comment_delete:%');
