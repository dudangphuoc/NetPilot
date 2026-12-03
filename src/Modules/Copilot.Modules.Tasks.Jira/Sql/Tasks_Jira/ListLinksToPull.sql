-- copilot:query ListLinksToPull :many
-- Links a manual pull re-reads: every linked task of the workspace (@all) or the tasks in @item_ids (one task, or the tasks of
-- one project listed by ListProjectItemIds); least recently synced first so repeated pulls over a large workspace make progress.
SELECT connection_id, jira_id
FROM tasks_jira.links
WHERE workspace_id = @workspace_id AND (@all OR item_id = ANY(@item_ids))
ORDER BY synced_at, id
LIMIT @limit;
