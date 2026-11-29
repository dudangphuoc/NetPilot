-- copilot:query InsertWorkspace :exec
INSERT INTO iam.workspaces (id, slug, name, created_at) VALUES (@id, @slug, @name, @now);
