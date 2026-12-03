-- copilot:query ListItemEvents :many
SELECT id, item_id, field, old::text AS old, new::text AS new, source, actor_person_id, at
FROM tasks.item_events
WHERE workspace_id = @workspace_id AND item_id = @item_id
ORDER BY at DESC, id DESC
LIMIT @limit;
