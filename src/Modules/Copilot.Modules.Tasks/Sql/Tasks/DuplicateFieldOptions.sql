-- copilot:query DuplicateFieldOptions :exec
INSERT INTO tasks.field_options (id, workspace_id, field_id, name, color, category, position)
SELECT md5(@target_project_id::text || o.id::text)::uuid, @target_workspace_id, md5(@target_project_id::text || o.field_id::text)::uuid,
       o.name, o.color, o.category, o.position
FROM tasks.field_options o
JOIN tasks.project_fields f ON f.workspace_id = o.workspace_id AND f.id = o.field_id
WHERE f.workspace_id = @source_workspace_id AND f.project_id = @source_project_id;
