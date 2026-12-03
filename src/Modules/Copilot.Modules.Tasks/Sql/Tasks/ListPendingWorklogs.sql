-- copilot:query ListPendingWorklogs :many
-- Copilot worklogs of the item not yet pushed to any system, oldest first.
SELECT w.id, w.item_id, w.person_id, p.display_name AS person_name, w.seconds, w.started_at, w.source, w.external_id, w.note
FROM tasks.item_worklogs w
LEFT JOIN tasks.people p ON p.workspace_id = w.workspace_id AND p.id = w.person_id
WHERE w.workspace_id = @workspace_id AND w.item_id = @item_id AND w.source = 'copilot' AND w.external_id IS NULL
ORDER BY w.started_at, w.id
LIMIT 50;
