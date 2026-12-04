-- copilot:query ListItemsByIds :many
-- Items of the workspace among @ids (unknown or foreign ids are left out); callers order and check completeness.
SELECT id, workspace_id, project_id, key, title, description, status, status_category, assignee_person_id, reporter_person_id, priority, due_at,
       estimate_seconds, story_points, labels, deleted_remote_at, created_at, updated_at, version, sprint_id
FROM tasks.items WHERE workspace_id = @workspace_id AND id = ANY(@ids) AND deleted_at IS NULL;
