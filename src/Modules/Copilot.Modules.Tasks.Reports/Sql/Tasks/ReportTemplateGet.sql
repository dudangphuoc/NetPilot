-- copilot:query ReportTemplateGet :one
SELECT id, kind, name, config::text AS config, created_at, updated_at
FROM tasks.report_templates
WHERE id = @id AND owner_user_id = @owner_user_id;
