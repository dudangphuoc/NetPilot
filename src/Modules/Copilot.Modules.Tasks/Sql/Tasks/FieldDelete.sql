-- copilot:query FieldDelete :exec
-- Options and values go with the field (ON DELETE CASCADE); sprints of an iteration field keep their items and lose field_id.
DELETE FROM tasks.project_fields WHERE workspace_id = @workspace_id AND id = @id;
