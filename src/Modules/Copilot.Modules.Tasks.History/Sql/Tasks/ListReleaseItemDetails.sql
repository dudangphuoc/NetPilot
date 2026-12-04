-- copilot:query ListReleaseItemDetails :many
-- Description and worklog notes of the tasks a release covers, as drafting sources (D25).
SELECT i.id AS item_id, i.key, i.title, i.description,
       coalesce((SELECT string_agg(w.note, ' | ' ORDER BY w.started_at)
                 FROM tasks.item_worklogs w
                 WHERE w.workspace_id = @workspace_id AND w.item_id = i.id AND w.note <> ''), '') AS worklog_notes
FROM tasks.items i
WHERE i.workspace_id = @workspace_id AND i.id = ANY(@ids::uuid[]) AND i.deleted_at IS NULL
ORDER BY i.key;
