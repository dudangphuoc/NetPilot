-- copilot:query GetSprint :one
SELECT id, workspace_id, project_id, name, starts_on, ends_on, state, closed_at, created_at, updated_at, field_id, duration_days
FROM tasks.sprints WHERE workspace_id = @workspace_id AND id = @id;
