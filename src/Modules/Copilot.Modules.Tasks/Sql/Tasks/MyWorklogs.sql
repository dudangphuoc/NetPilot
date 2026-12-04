-- copilot:query MyWorklogs :many
-- copilot:no-workspace worklogs of the caller @user_id (through tasks.people.user_id) in projects they are a member of, started in [@from, @to).
SELECT w.id, w.item_id, i.project_id, p.key AS project_key, i.key AS item_key, i.title AS item_title, w.seconds, w.started_at, w.source, w.note
FROM tasks.project_members m
JOIN tasks.projects p ON p.id = m.project_id
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.deleted_at IS NULL
JOIN tasks.item_worklogs w ON w.workspace_id = i.workspace_id AND w.item_id = i.id
JOIN tasks.people pe ON pe.workspace_id = w.workspace_id AND pe.id = w.person_id
WHERE m.user_id = @user_id AND pe.user_id = @user_id AND w.started_at >= @from AND w.started_at < @to
ORDER BY w.started_at, w.id
LIMIT 2000;
