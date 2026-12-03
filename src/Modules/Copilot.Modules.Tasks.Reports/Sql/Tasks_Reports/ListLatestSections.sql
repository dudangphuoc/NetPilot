-- copilot:query ListLatestSections :many
-- Latest version of every section, in document order.
SELECT id, template_id, section_key, version, position, kind, title, html, created_by, created_at
FROM (SELECT DISTINCT ON (section_key) id, template_id, section_key, version, position, kind, title, html, created_by, created_at
      FROM tasks_reports.template_sections
      WHERE workspace_id = @workspace_id AND template_id = @template_id
      ORDER BY section_key, version DESC) latest
ORDER BY position, section_key;
