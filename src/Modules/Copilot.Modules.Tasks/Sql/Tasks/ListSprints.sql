-- copilot:query ListSprints :many
-- @project_id set = sprints of that project plus workspace-wide ones. Active first, then planned, then closed; newest start first.
SELECT id, workspace_id, project_id, name, starts_on, ends_on, state, closed_at, created_at, updated_at, field_id, duration_days
FROM tasks.sprints
WHERE workspace_id = @workspace_id
  AND (@project_id::uuid IS NULL OR project_id IS NULL OR project_id = @project_id)
  AND (@include_closed::boolean OR state <> 'closed')
ORDER BY CASE state WHEN 'active' THEN 0 WHEN 'planned' THEN 1 ELSE 2 END, starts_on DESC, id DESC
LIMIT 200;
