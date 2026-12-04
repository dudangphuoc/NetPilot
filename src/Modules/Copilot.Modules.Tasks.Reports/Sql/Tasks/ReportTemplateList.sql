-- copilot:query ReportTemplateList :many
SELECT id, kind, name, config::text AS config, created_at, updated_at
FROM tasks.report_templates
WHERE owner_user_id = @owner_user_id
ORDER BY updated_at DESC, id DESC
LIMIT 200;
