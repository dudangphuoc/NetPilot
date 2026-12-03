-- copilot:query GetLatestSection :one
SELECT id, template_id, section_key, version, position, kind, title, html, created_by, created_at
FROM tasks_reports.template_sections
WHERE workspace_id = @workspace_id AND template_id = @template_id AND section_key = @section_key
ORDER BY version DESC
LIMIT 1;
