-- copilot:query LockLinkByItem :one
SELECT id, connection_id, jira_id, jira_key, item_id, jira_updated, base::text AS base, synced_at, conflict::text AS conflict
FROM tasks_jira.links
WHERE workspace_id = @workspace_id AND item_id = @item_id
FOR UPDATE;
