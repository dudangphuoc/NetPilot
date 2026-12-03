-- copilot:query EnsureProject :scalar
-- Returns the project with @key, creating it with @name when the workspace has none (sync features map remote projects by key).
INSERT INTO tasks.projects (id, workspace_id, key, name, created_at, updated_at)
VALUES (@id, @workspace_id, @key, @name, @now, @now)
ON CONFLICT (workspace_id, key) DO UPDATE SET updated_at = tasks.projects.updated_at
RETURNING id;
