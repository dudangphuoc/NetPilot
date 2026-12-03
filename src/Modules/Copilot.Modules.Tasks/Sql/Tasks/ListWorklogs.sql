-- copilot:query ListWorklogs :many
SELECT w.id, w.item_id, w.person_id, p.display_name AS person_name, w.seconds, w.started_at, w.source, w.external_id, w.note, w.push_error
FROM tasks.item_worklogs w
LEFT JOIN tasks.people p ON p.workspace_id = w.workspace_id AND p.id = w.person_id
WHERE w.workspace_id = @workspace_id AND w.item_id = @item_id
ORDER BY w.started_at, w.id
LIMIT @limit;
