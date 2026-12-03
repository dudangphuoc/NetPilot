-- copilot:query ListJournalRefs :many
-- Ids in system @source of the item's comments and worklogs already stored: imported from it, or pushed to it from Copilot.
SELECT 'comment' AS kind, CASE WHEN source = 'copilot' THEN substr(external_id, length(@source) + 2) ELSE external_id END AS external_id
FROM tasks.item_comments
WHERE workspace_id = @workspace_id AND item_id = @item_id
  AND (source = @source OR (source = 'copilot' AND external_id LIKE @source || ':%'))
UNION ALL
SELECT 'worklog', CASE WHEN source = 'copilot' THEN substr(external_id, length(@source) + 2) ELSE external_id END
FROM tasks.item_worklogs
WHERE workspace_id = @workspace_id AND item_id = @item_id
  AND (source = @source OR (source = 'copilot' AND external_id LIKE @source || ':%'));
