-- copilot:query InsightIterations :many
SELECT s.id, s.name, s.starts_on, s.ends_on, s.state,
       count(i.id)::int AS total,
       count(i.id) FILTER (WHERE i.status_category = 'todo')::int AS todo,
       count(i.id) FILTER (WHERE i.status_category = 'in_progress')::int AS in_progress,
       count(i.id) FILTER (WHERE i.status_category = 'done')::int AS done
FROM tasks.sprints s
LEFT JOIN tasks.items i
       ON i.workspace_id = s.workspace_id AND i.sprint_id = s.id AND i.project_id = @project_id AND i.deleted_remote_at IS NULL AND i.deleted_at IS NULL
WHERE s.workspace_id = @workspace_id AND s.project_id = @project_id
  AND (@iteration_id::uuid IS NULL OR s.id = @iteration_id::uuid)
GROUP BY s.id, s.name, s.starts_on, s.ends_on, s.state
ORDER BY s.starts_on, s.id;
