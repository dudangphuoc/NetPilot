-- copilot:query LockTemplate :scalar
-- Serialises section edits of one template so two editors cannot both write version n+1.
SELECT id FROM tasks_reports.templates WHERE workspace_id = @workspace_id AND id = @id FOR UPDATE;
