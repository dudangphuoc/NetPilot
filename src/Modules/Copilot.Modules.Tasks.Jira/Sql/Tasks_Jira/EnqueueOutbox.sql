-- copilot:query EnqueueOutbox :exec
-- Only items mirrored by a Jira issue, or living in a project fed by Jira (Q4c), are queued. A new change resets the backoff and
-- bumps the version so a push already in flight does not delete the row.
INSERT INTO tasks_jira.outbox (id, workspace_id, item_id, fields, version, attempts, next_at, last_error, created_at, updated_at)
SELECT @id, @workspace_id, @item_id, to_jsonb(@fields::text[]), 1, 0, @now, '', @now, @now
WHERE EXISTS (SELECT 1 FROM tasks_jira.links WHERE workspace_id = @workspace_id AND item_id = @item_id)
   OR EXISTS (SELECT 1 FROM tasks_jira.project_links WHERE workspace_id = @workspace_id AND project_id = @project_id)
ON CONFLICT (workspace_id, item_id) DO UPDATE
SET fields = (SELECT coalesce(jsonb_agg(DISTINCT f), '[]'::jsonb) FROM jsonb_array_elements_text(tasks_jira.outbox.fields || EXCLUDED.fields) AS f),
    version = tasks_jira.outbox.version + 1, attempts = 0, next_at = EXCLUDED.next_at, updated_at = EXCLUDED.updated_at;
