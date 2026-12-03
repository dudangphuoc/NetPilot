-- copilot:query ProjectSyncWorkspaceMember :exec
-- Copy of a project membership into iam.members of the hidden workspace (D4): owner, admin, developer or viewer.
INSERT INTO iam.members (workspace_id, user_id, role, created_at) VALUES (@workspace_id, @user_id, @role, @now)
ON CONFLICT (workspace_id, user_id) DO UPDATE SET role = EXCLUDED.role;
