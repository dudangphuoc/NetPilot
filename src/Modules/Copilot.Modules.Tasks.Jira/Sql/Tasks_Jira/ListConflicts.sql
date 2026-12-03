-- copilot:query ListConflicts :many
-- A null @item_id lists the whole workspace (newest 500 links); a set one lists that task only.
SELECT item_id, jira_key, conflict::text AS conflict, synced_at
FROM tasks_jira.links
WHERE workspace_id = @workspace_id AND conflict IS NOT NULL AND (@item_id::uuid IS NULL OR item_id = @item_id)
ORDER BY synced_at DESC, id
LIMIT 500;
