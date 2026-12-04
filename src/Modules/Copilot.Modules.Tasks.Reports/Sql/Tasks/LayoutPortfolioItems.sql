-- copilot:query LayoutPortfolioItems :many
WITH mine AS (SELECT m.project_id FROM tasks.project_members m WHERE m.user_id = @user_id)
SELECT i.id, i.project_id, i.key, i.title, i.status, i.status_category, i.created_at, i.updated_at,
       coalesce((SELECT jsonb_object_agg(lower(f.name), coalesce(o.name, v.text_value, v.number_value::text, v.date_value::text))
                 FROM tasks.item_field_values v
                 JOIN tasks.project_fields f ON f.workspace_id = v.workspace_id AND f.id = v.field_id
                 LEFT JOIN tasks.field_options o ON o.workspace_id = v.workspace_id AND o.id = v.option_id
                 WHERE v.workspace_id = i.workspace_id AND v.item_id = i.id), '{}'::jsonb)::text AS fields
FROM mine
JOIN tasks.projects p ON p.id = mine.project_id AND p.closed_at IS NULL
JOIN tasks.items i ON i.workspace_id = p.workspace_id AND i.project_id = p.id AND i.deleted_at IS NULL
ORDER BY p.created_at, p.id, i.created_at, i.id
LIMIT 2000;
