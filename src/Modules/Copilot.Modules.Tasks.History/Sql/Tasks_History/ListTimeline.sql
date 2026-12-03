-- copilot:query ListTimeline :many
-- Newest first on (at, id); @kind matches the base kind ("task") or one exact kind ("task.updated"); keyset after @before_id.
SELECT e.id, e.project_id, e.item_id, e.kind, e.ref::text AS ref, e.body, e.author_person_id, e.author_user_id, e.at, e.editable, e.revision, e.updated_at
FROM tasks_history.entries e
WHERE e.workspace_id = @workspace_id
  AND (@project_id::uuid IS NULL OR e.project_id = @project_id)
  AND (@item_id::uuid IS NULL OR e.item_id = @item_id)
  AND (@kind::text IS NULL OR e.kind = @kind OR split_part(e.kind, '.', 1) = @kind)
  AND (@before_id::uuid IS NULL OR (e.at, e.id) < (SELECT b.at, b.id FROM tasks_history.entries b WHERE b.workspace_id = @workspace_id AND b.id = @before_id))
ORDER BY e.at DESC, e.id DESC
LIMIT @limit;
