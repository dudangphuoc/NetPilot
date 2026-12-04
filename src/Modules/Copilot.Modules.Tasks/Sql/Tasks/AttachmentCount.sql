-- copilot:query AttachmentCount :scalar
SELECT count(*)::int FROM tasks.item_attachments WHERE workspace_id = @workspace_id AND item_id = @item_id AND deleted_at IS NULL;
