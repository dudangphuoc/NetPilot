-- copilot:query LayoutTemplates :many
SELECT * FROM (
    SELECT DISTINCT ON (l.layout_key) l.id, l.layout_key, l.version, l.project_id, l.owner_user_id, l.name, l.body::text AS body, l.is_template,
           l.created_by, l.created_at
    FROM tasks.report_layouts l
    WHERE l.owner_user_id = @user_id
       OR l.project_id IN (SELECT m.project_id FROM tasks.project_members m WHERE m.user_id = @user_id)
    ORDER BY l.layout_key, l.version DESC
) latest
WHERE is_template
ORDER BY name, id;
