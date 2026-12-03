-- copilot:query LockEntry :one
SELECT id, project_id, item_id, kind, ref::text AS ref, body, author_person_id, author_user_id, at, editable, revision, updated_at
FROM tasks_history.entries
WHERE workspace_id = @workspace_id AND id = @id
FOR UPDATE;
