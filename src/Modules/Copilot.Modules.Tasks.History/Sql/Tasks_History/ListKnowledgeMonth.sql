-- copilot:query ListKnowledgeMonth :many
-- Every entry of one project (NULL = without project) in [@month_from, @month_to), oldest first: one Knowledge document.
SELECT e.id, e.revision, e.kind, e.body, e.author_person_id, e.at
FROM tasks_history.entries e
WHERE e.workspace_id = @workspace_id
  AND e.project_id IS NOT DISTINCT FROM @project_id::uuid
  AND e.at >= @month_from AND e.at < @month_to
ORDER BY e.at, e.id
LIMIT @limit;
