-- copilot:query RepointLink :exec
-- Explicit pull by key found the linked task deleted: the link now mirrors the freshly created task and starts a new baseline.
UPDATE tasks_jira.links SET item_id = @item_id, jira_key = @jira_key, jira_updated = @jira_updated, base = @base_json::jsonb, conflict = NULL,
    synced_at = @now
WHERE workspace_id = @workspace_id AND id = @id;
