-- copilot:query FieldStatusOption :one
-- has_options false = the project has no status options yet and any status is accepted.
SELECT count(o.id) > 0 AS has_options,
       (array_agg(o.name ORDER BY o.position) FILTER (WHERE lower(o.name) = lower(@status)))[1] AS name,
       (array_agg(o.category ORDER BY o.position) FILTER (WHERE lower(o.name) = lower(@status)))[1] AS category,
       (array_agg(o.name ORDER BY o.position))[1] AS first_name,
       (array_agg(o.category ORDER BY o.position))[1] AS first_category
FROM tasks.project_fields f JOIN tasks.field_options o ON o.workspace_id = f.workspace_id AND o.field_id = f.id
WHERE f.workspace_id = @workspace_id AND f.project_id = @project_id AND f.kind = 'status';
