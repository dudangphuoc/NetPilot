-- copilot:query FieldValueUpsert :exec
INSERT INTO tasks.item_field_values (workspace_id, item_id, field_id, text_value, number_value, date_value, option_id, updated_at)
VALUES (@workspace_id, @item_id, @field_id, @text_value, @number_value, @date_value, @option_id, @now)
ON CONFLICT (item_id, field_id) DO UPDATE SET text_value = excluded.text_value, number_value = excluded.number_value,
    date_value = excluded.date_value, option_id = excluded.option_id, updated_at = excluded.updated_at
WHERE tasks.item_field_values.workspace_id = @workspace_id;
