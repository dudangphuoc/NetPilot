-- copilot:query UserTemplateGet :one
-- A user template belongs to its owner; the caller still needs read on the source project (D43).
SELECT t.id, t.name, t.source_project_id, t.created_at
FROM tasks.user_project_templates t
WHERE t.id = @id AND t.owner_user_id = @owner_user_id;
