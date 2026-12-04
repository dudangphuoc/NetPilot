-- copilot:query ReportTemplateDelete :exec
DELETE FROM tasks.report_templates WHERE id = @id AND owner_user_id = @owner_user_id;
