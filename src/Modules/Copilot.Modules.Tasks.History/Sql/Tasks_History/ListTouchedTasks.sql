-- copilot:query ListTouchedTasks :many
-- One row per task with a task.* entry in (@range_from, @range_to]: its key and its latest entry in the range.
-- task.pdf_exported only records a file export, not a change of the task, so it does not count as touching it.
SELECT t.item_id, t.key, t.body, t.at
FROM (
    SELECT DISTINCT ON (e.item_id) e.item_id, coalesce(e.ref ->> 'key', '') AS key, e.body, e.at
    FROM tasks_history.entries e
    WHERE e.workspace_id = @workspace_id
      AND e.item_id IS NOT NULL
      AND split_part(e.kind, '.', 1) = 'task'
      AND e.kind <> 'task.pdf_exported'
      AND EXISTS (SELECT 1 FROM tasks.items i WHERE i.workspace_id = e.workspace_id AND i.id = e.item_id AND i.deleted_at IS NULL)
      AND (@project_id::uuid IS NULL OR e.project_id = @project_id)
      AND (@range_from::timestamptz IS NULL OR e.at > @range_from)
      AND e.at <= @range_to
    ORDER BY e.item_id, e.at DESC, e.id DESC
) t
ORDER BY t.key
LIMIT @limit;
