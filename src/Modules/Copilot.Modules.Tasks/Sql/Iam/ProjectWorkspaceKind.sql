-- copilot:query ProjectWorkspaceKind :scalar
-- 'project' for the hidden workspace of a project (access then comes from project members only), 'standard' otherwise.
SELECT kind FROM iam.workspaces WHERE id = @workspace_id;
