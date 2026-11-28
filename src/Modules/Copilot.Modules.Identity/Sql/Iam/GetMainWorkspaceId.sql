-- copilot:query GetMainWorkspaceId :scalar
-- copilot:no-workspace finds the main workspace, whose profile is the instance's identity (C-51)
SELECT id FROM iam.workspaces WHERE slug = 'main' AND deleted_at IS NULL;
