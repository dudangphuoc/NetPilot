-- copilot:query InsertSections :exec
-- Version 1 of every section cut from an uploaded template.
INSERT INTO tasks_reports.template_sections (id, workspace_id, template_id, section_key, version, position, kind, title, html, created_by, created_at)
SELECT s.id, @workspace_id, @template_id, s.section_key, 1, s.position, s.kind, s.title, s.html, @created_by, @now
FROM unnest(@ids::uuid[], @section_keys::text[], @positions::int[], @kinds::text[], @titles::text[], @htmls::text[])
     AS s(id, section_key, position, kind, title, html);
