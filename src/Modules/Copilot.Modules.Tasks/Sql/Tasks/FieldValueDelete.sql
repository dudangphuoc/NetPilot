-- copilot:query FieldValueDelete :exec
DELETE FROM tasks.item_field_values WHERE workspace_id = @workspace_id AND item_id = @item_id AND field_id = @field_id;
