-- copilot:query WorkspaceSlugTaken :scalar
SELECT EXISTS (SELECT 1 FROM iam.workspaces WHERE slug = @slug);
