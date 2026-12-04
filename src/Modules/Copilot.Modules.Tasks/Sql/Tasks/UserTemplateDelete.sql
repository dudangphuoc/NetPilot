-- copilot:query UserTemplateDelete :exec
-- Only the owner deletes a user template; builtin templates live in code and never reach this table.
DELETE FROM tasks.user_project_templates WHERE id = @id AND owner_user_id = @owner_user_id;
