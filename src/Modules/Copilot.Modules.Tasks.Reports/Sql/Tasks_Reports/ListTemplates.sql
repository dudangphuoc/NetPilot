-- copilot:query ListTemplates :many
SELECT t.id, t.name, t.source_file_id, t.css,
       (SELECT count(DISTINCT s.section_key)::int FROM tasks_reports.template_sections s
        WHERE s.workspace_id = t.workspace_id AND s.template_id = t.id) AS section_count,
       t.created_by, t.created_at, t.updated_at
FROM tasks_reports.templates t
WHERE t.workspace_id = @workspace_id
ORDER BY t.created_at DESC, t.id DESC
LIMIT 500;
