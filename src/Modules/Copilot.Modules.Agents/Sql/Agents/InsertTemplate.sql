-- copilot:query InsertTemplate :exec
INSERT INTO agents.templates (id, workspace_id, key, version, body, created_by, created_at)
VALUES (@id, @workspace_id, @key, @version, @body, @created_by, @now);
