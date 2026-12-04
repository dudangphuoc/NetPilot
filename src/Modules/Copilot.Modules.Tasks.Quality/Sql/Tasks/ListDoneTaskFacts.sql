-- copilot:query ListDoneTaskFacts :many
-- Assigned tasks whose last change of status_category to done falls in [@from, @to), with the facts the quality metrics
-- need: first change to in_progress before that done (null when the task never was in progress) and whether the task was
-- ever moved out of done before @to. Tasks whose Jira issue was deleted (deleted_remote_at) are left out.
WITH moves AS (
    SELECT e.item_id, e.at, e.old #>> '{}' AS old_category, e.new #>> '{}' AS new_category
    FROM tasks.item_events e
    WHERE e.workspace_id = @workspace_id AND e.field = 'status_category'
), last_done AS (
    SELECT item_id, max(at) AS done_at FROM moves WHERE new_category = 'done' GROUP BY item_id
)
SELECT i.id AS item_id, i.assignee_person_id AS person_id, d.done_at, i.due_at,
       (SELECT min(m.at) FROM moves m WHERE m.item_id = i.id AND m.new_category = 'in_progress' AND m.at <= d.done_at) AS in_progress_at,
       EXISTS (SELECT 1 FROM moves m WHERE m.item_id = i.id AND m.old_category = 'done' AND m.new_category <> 'done' AND m.at < @to) AS reopened
FROM last_done d
JOIN tasks.items i ON i.workspace_id = @workspace_id AND i.id = d.item_id
WHERE d.done_at >= @from AND d.done_at < @to AND i.assignee_person_id IS NOT NULL AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
  AND (@person_id::uuid IS NULL OR i.assignee_person_id = @person_id)
ORDER BY d.done_at, i.id;
