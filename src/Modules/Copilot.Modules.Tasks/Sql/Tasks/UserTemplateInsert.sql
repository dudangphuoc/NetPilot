-- copilot:query UserTemplateInsert :exec
INSERT INTO tasks.user_project_templates (id, owner_user_id, name, source_project_id, created_at)
VALUES (@id, @owner_user_id, @name, @source_project_id, @now);
