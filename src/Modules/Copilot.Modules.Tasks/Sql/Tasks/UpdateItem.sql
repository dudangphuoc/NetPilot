-- copilot:query UpdateItem :exec
-- Optimistic: affects no row when @version is no longer the stored version.
UPDATE tasks.items SET key = @key, project_id = @project_id, title = @title, description = @description, status = @status, status_category = @status_category,
    assignee_person_id = @assignee_person_id, priority = @priority, due_at = @due_at, estimate_seconds = @estimate_seconds,
    story_points = @story_points, labels = @labels, deleted_remote_at = @deleted_remote_at, sprint_id = @sprint_id, updated_at = @now, version = version + 1
WHERE workspace_id = @workspace_id AND id = @id AND version = @version;
