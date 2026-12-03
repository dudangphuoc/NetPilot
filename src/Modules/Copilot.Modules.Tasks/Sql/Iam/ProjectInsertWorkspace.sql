-- copilot:query ProjectInsertWorkspace :exec
-- copilot:no-workspace creates the hidden workspace a new project owns (C-63, D3).
INSERT INTO iam.workspaces (id, slug, name, created_at, kind) VALUES (@id, @slug, @name, @now, 'project');
