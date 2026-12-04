-- copilot:query ListEntriesInRange :many
-- Entries of one exact kind in (@range_from, @range_to], oldest first; feeds the release collection.
SELECT e.id, e.project_id, e.item_id, e.kind, e.ref::text AS ref, e.body, e.author_person_id, e.author_user_id, e.at, e.editable, e.revision, e.updated_at
FROM tasks_history.entries e
WHERE e.workspace_id = @workspace_id
  AND (@project_id::uuid IS NULL OR e.project_id = @project_id)
  AND e.kind = @kind
  AND (e.item_id IS NULL OR EXISTS (SELECT 1 FROM tasks.items i WHERE i.workspace_id = e.workspace_id AND i.id = e.item_id AND i.deleted_at IS NULL))
  AND (@range_from::timestamptz IS NULL OR e.at > @range_from)
  AND e.at <= @range_to
ORDER BY e.at, e.id
LIMIT @limit;
