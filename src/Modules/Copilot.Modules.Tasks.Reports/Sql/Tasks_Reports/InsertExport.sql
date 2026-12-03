-- copilot:query InsertExport :exec
INSERT INTO tasks_reports.exports (id, workspace_id, template_id, item_ids, format, file_id, file_name, created_by, created_at)
VALUES (@id, @workspace_id, @template_id, @item_ids, @format, @file_id, @file_name, @created_by, @now);
