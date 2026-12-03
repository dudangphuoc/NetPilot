-- copilot:query LayoutDuplicate :exec
INSERT INTO tasks.report_layouts (id, layout_key, version, project_id, owner_user_id, name, body, is_template, created_by, created_at)
SELECT md5(@target_project_id::text || l.id::text)::uuid, md5(@target_project_id::text || l.layout_key), 1, @target_project_id::uuid, NULL,
       l.name, l.body, false, l.created_by, @now
FROM (SELECT DISTINCT ON (layout_key) id, layout_key, name, body, created_by
      FROM tasks.report_layouts
      WHERE project_id = @source_project_id::uuid
      ORDER BY layout_key, version DESC) l;
