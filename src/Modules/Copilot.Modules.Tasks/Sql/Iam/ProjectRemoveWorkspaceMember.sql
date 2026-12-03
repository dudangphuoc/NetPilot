-- copilot:query ProjectRemoveWorkspaceMember :exec
DELETE FROM iam.members WHERE workspace_id = @workspace_id AND user_id = @user_id;
