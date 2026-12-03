-- copilot:query LayoutList :many
SELECT * FROM (
    SELECT DISTINCT ON (layout_key) id, layout_key, version, project_id, owner_user_id, name, body::text AS body, is_template, created_by, created_at
    FROM tasks.report_layouts
    WHERE project_id IS NOT DISTINCT FROM @project_id::uuid AND owner_user_id IS NOT DISTINCT FROM @owner_user_id::uuid
    ORDER BY layout_key, version DESC
) latest
ORDER BY created_at DESC, id DESC;
