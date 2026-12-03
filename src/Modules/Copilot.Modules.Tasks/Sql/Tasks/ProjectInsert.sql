-- copilot:query ProjectInsert :exec
INSERT INTO tasks.projects (id, workspace_id, key, name, short_description, template, created_by, created_at, updated_at)
VALUES (@id, @workspace_id, @key, @name, @short_description, @template, @created_by, @now, @now);
