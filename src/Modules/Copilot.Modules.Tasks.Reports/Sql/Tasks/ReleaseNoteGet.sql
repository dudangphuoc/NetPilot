-- copilot:query ReleaseNoteGet :one
SELECT i.workspace_id, i.project_id, coalesce(n.note, '') AS note
FROM tasks.items i
LEFT JOIN tasks.item_release_notes n ON n.workspace_id = i.workspace_id AND n.item_id = i.id
WHERE i.id = @item_id AND i.deleted_at IS NULL;
