-- copilot:query ReleaseNoteUpsert :exec
INSERT INTO tasks.item_release_notes (workspace_id, item_id, note, updated_by, updated_at)
VALUES (@workspace_id, @item_id, @note, @updated_by, @now)
ON CONFLICT (workspace_id, item_id) DO UPDATE SET note = EXCLUDED.note, updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at;
