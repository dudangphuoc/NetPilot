-- copilot:query ReleaseNoteTarget :one
SELECT workspace_id, project_id FROM tasks.items WHERE id = @item_id AND deleted_at IS NULL;
