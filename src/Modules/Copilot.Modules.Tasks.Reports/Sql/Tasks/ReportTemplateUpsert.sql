-- copilot:query ReportTemplateUpsert :exec
INSERT INTO tasks.report_templates (id, owner_user_id, kind, name, config, created_at, updated_at)
VALUES (@id, @owner_user_id, @kind, @name, @config::jsonb, @now, @now)
ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name, config = EXCLUDED.config, updated_at = EXCLUDED.updated_at
WHERE tasks.report_templates.owner_user_id = EXCLUDED.owner_user_id;
