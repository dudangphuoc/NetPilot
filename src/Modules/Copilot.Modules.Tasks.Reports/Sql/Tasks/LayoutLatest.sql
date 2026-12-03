-- copilot:query LayoutLatest :one
SELECT id, layout_key, version, project_id, owner_user_id, name, body::text AS body, is_template, created_by, created_at
FROM tasks.report_layouts
WHERE layout_key = @layout_key AND project_id IS NOT DISTINCT FROM @project_id::uuid AND owner_user_id IS NOT DISTINCT FROM @owner_user_id::uuid
ORDER BY version DESC
LIMIT 1;
