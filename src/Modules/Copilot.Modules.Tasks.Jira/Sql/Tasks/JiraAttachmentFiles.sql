-- copilot:query JiraAttachmentFiles :many
-- Jira attachments already imported on the task, deleted ones included so a sync does not download them again.
SELECT external_id, file_id, deleted_at IS NULL AS live
FROM tasks.item_attachments
WHERE workspace_id = @workspace_id AND item_id = @item_id AND source = 'jira' AND external_id IS NOT NULL;
