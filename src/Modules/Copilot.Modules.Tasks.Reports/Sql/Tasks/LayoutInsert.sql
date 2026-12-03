-- copilot:query LayoutInsert :scalar
WITH next AS (SELECT coalesce(max(version), 0) + 1 AS v FROM tasks.report_layouts WHERE layout_key = @layout_key)
INSERT INTO tasks.report_layouts (id, layout_key, version, project_id, owner_user_id, name, body, is_template, created_by, created_at)
SELECT @id, @layout_key, next.v, @project_id::uuid, @owner_user_id::uuid, @name, @body::jsonb, @is_template, @created_by, @now
FROM next
RETURNING version;
