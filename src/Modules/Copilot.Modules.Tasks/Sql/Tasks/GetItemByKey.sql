-- copilot:query GetItemByKey :one
SELECT id, workspace_id, project_id, key, title, description, status, status_category, assignee_person_id, reporter_person_id, priority, due_at,
       estimate_seconds, story_points, labels, deleted_remote_at, created_at, updated_at, version, sprint_id
FROM tasks.items WHERE workspace_id = @workspace_id AND key = upper(@key::text) AND deleted_at IS NULL;
