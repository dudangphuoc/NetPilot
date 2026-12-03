-- copilot:query InsertSection :exec
INSERT INTO tasks_reports.template_sections (id, workspace_id, template_id, section_key, version, position, kind, title, html, created_by, created_at)
VALUES (@id, @workspace_id, @template_id, @section_key, @version, @position, @kind, @title, @html, @created_by, @now);
