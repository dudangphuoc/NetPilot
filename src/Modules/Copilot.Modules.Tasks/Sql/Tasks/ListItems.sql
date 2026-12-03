-- copilot:query ListItems :many
-- Newest first, keyset on id (uuid v7); every filter is optional.
SELECT id, workspace_id, project_id, key, title, description, status, status_category, assignee_person_id, reporter_person_id, priority, due_at,
       estimate_seconds, story_points, labels, deleted_remote_at, created_at, updated_at, version
FROM tasks.items
WHERE workspace_id = @workspace_id
  AND (@project_id::uuid IS NULL OR project_id = @project_id)
  AND (@status::text IS NULL OR status = @status)
  AND (@assignee_person_id::uuid IS NULL OR assignee_person_id = @assignee_person_id)
  AND (@after_id::uuid IS NULL OR id < @after_id)
ORDER BY id DESC
LIMIT @limit;
