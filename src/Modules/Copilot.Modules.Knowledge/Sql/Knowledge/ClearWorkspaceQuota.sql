-- copilot:query ClearWorkspaceQuota :exec
DELETE FROM knowledge.workspace_quotas WHERE workspace_id = @workspace_id;
