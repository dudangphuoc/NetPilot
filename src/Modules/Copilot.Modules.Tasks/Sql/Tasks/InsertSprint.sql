-- copilot:query InsertSprint :exec
INSERT INTO tasks.sprints (id, workspace_id, project_id, name, starts_on, ends_on, state, closed_at, created_at, updated_at, field_id, duration_days)
VALUES (@id, @workspace_id, @project_id, @name, @starts_on, @ends_on, @state, NULL, @now, @now, @field_id, @duration_days);
