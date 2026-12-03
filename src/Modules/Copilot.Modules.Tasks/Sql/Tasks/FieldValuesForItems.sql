-- copilot:query FieldValuesForItems :many
SELECT item_id, field_id, text_value, number_value, date_value, option_id
FROM tasks.item_field_values WHERE workspace_id = @workspace_id AND item_id = ANY (@item_ids::uuid[]);
