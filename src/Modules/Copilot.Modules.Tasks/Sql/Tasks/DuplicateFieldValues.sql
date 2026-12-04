-- copilot:query DuplicateFieldValues :exec
INSERT INTO tasks.item_field_values (workspace_id, item_id, field_id, text_value, number_value, date_value, option_id, updated_at)
SELECT @target_workspace_id, md5(@target_project_id::text || v.item_id::text)::uuid, md5(@target_project_id::text || v.field_id::text)::uuid,
       v.text_value, v.number_value, v.date_value,
       CASE WHEN v.option_id IS NULL THEN NULL ELSE md5(@target_project_id::text || v.option_id::text)::uuid END, @now
FROM tasks.item_field_values v
JOIN tasks.items i ON i.workspace_id = v.workspace_id AND i.id = v.item_id
WHERE i.workspace_id = @source_workspace_id AND i.project_id = @source_project_id AND i.status_category <> 'done' AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL;
