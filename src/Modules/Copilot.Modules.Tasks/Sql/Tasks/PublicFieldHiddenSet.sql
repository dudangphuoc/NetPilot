-- copilot:query PublicFieldHiddenSet :exec
UPDATE tasks.project_fields SET public_hidden = @hidden, updated_at = @now
WHERE workspace_id = @workspace_id AND project_id = @project_id AND id = @field_id;
