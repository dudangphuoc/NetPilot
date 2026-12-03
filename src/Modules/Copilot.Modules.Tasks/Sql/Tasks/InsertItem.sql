-- copilot:query InsertItem :exec
INSERT INTO tasks.items (id, workspace_id, project_id, key, title, description, status, status_category, assignee_person_id, reporter_person_id,
    priority, due_at, estimate_seconds, story_points, labels, deleted_remote_at, sprint_id, created_at, updated_at, version)
VALUES (@id, @workspace_id, @project_id, @key, @title, @description, @status, @status_category, @assignee_person_id, @reporter_person_id,
    @priority, @due_at, @estimate_seconds, @story_points, @labels, NULL, @sprint_id, @now, @now, 1);
