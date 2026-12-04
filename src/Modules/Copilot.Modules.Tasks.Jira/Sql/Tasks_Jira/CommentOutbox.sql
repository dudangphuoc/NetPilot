-- copilot:query CommentOutbox :exec
-- A Copilot comment already pushed to Jira was edited or deleted (plan 13 D54): the item's outbox row gets "<op>:<comment id>" in fields
-- (op comment_update | comment_delete); JiraCommentPush replays it on the next push. Only items mirrored by a Jira issue are queued.
INSERT INTO tasks_jira.outbox (id, workspace_id, item_id, fields, version, attempts, next_at, last_error, created_at, updated_at)
SELECT @id, @workspace_id, @item_id, jsonb_build_array(@op::text || ':' || @comment_id::text), 1, 0, @now, '', @now, @now
WHERE EXISTS (SELECT 1 FROM tasks_jira.links WHERE workspace_id = @workspace_id AND item_id = @item_id)
ON CONFLICT (workspace_id, item_id) DO UPDATE
SET fields = (SELECT coalesce(jsonb_agg(DISTINCT f), '[]'::jsonb) FROM jsonb_array_elements_text(tasks_jira.outbox.fields || EXCLUDED.fields) AS f),
    version = tasks_jira.outbox.version + 1, attempts = 0, next_at = EXCLUDED.next_at, updated_at = EXCLUDED.updated_at;
