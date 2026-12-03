-- copilot:query IsWorkspaceMember :scalar
-- True when @user_id is a member of the live workspace (a task person may only be linked to a member).
SELECT EXISTS (SELECT 1 FROM iam.members m JOIN iam.workspaces w ON w.id = m.workspace_id
               WHERE m.workspace_id = @workspace_id AND m.user_id = @user_id AND w.deleted_at IS NULL);
