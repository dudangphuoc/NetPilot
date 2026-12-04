-- copilot:query DuplicateFieldMap :many
-- Source field and option ids with the ids their copies get (same formula as DuplicateFields, DuplicateFieldOptions).
SELECT f.id AS source_id, md5(@target_project_id::text || f.id::text)::uuid AS target_id
FROM tasks.project_fields f
WHERE f.workspace_id = @source_workspace_id AND f.project_id = @source_project_id
UNION ALL
SELECT o.id, md5(@target_project_id::text || o.id::text)::uuid
FROM tasks.field_options o
JOIN tasks.project_fields f ON f.workspace_id = o.workspace_id AND f.id = o.field_id
WHERE f.workspace_id = @source_workspace_id AND f.project_id = @source_project_id;
