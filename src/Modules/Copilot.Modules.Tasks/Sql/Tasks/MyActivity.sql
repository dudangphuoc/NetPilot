-- copilot:query MyActivity :many
-- copilot:no-workspace item changes made by the caller @user_id (through tasks.people.user_id) in projects they are a member of, newest first.
SELECT e.id, e.item_id, i.project_id, p.key AS project_key, i.key AS item_key, i.title AS item_title, e.field, e.old::text AS old, e.new::text AS new,
       e.source, e.at
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.deleted_at IS NULL
JOIN tasks.item_events e ON e.workspace_id = i.workspace_id AND e.item_id = i.id
JOIN tasks.people pe ON pe.workspace_id = e.workspace_id AND pe.id = e.actor_person_id
WHERE m.user_id = @user_id AND pe.user_id = @user_id AND (@before::timestamptz IS NULL OR e.at < @before::timestamptz)
ORDER BY e.at DESC, e.id DESC
LIMIT @limit;
